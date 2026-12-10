using System.Linq.Expressions;
using System.Security.Claims;
using Bolao.Api.Autenticacao;
using Bolao.Api.Comum;
using Bolao.Api.Resultados;
using Bolao.Domain.Boloes;
using Bolao.Domain.Jogos;
using Bolao.Domain.Loterias;
using Bolao.Infra.Persistencia;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Bolao.Api.Jogos;

public static class JogosEndpoints
{
    public sealed record JogoRequest(int[]? Dezenas);
    public sealed record ImportarJogosRequest(Guid[]? JogoIds);

    public sealed record JogoResponse(
        Guid Id, int Numero, int[] Dezenas, string Chave,
        Guid ParticipacaoId, Guid AutorId, string AutorNome, Guid? CopiadoDeJogoId, DateTimeOffset CriadoEm);
    public sealed record MeuJogoResponse(
        Guid JogoId, Guid BolaoId, string BolaoNome, Loteria Loteria, int Concurso, int Numero, int[] Dezenas);
    public sealed record ImportacaoResponse(Guid JogoId, string Situacao, Guid? NovoJogoId);

    /// <summary>Situações de cada jogo na importação.</summary>
    public static class SituacaoDaImportacao
    {
        public const string Importado = "importado";
        public const string OutroTamanho = "outro_tamanho";
        public const string Repetido = "repetido";
        public const string NaoEncontrado = "nao_encontrado";
    }

    private const int MaximoDeJogosPorImportacao = 100;

    public static void MapJogos(this IEndpointRouteBuilder app)
    {
        var jogos = app.MapGroup("/pools/{id:guid}/games").WithTags("Jogos");
        jogos.MapGet("", Listar);
        jogos.MapPost("", Cadastrar);
        jogos.MapPut("/{jogoId:guid}", Alterar);
        jogos.MapDelete("/{jogoId:guid}", Remover);
        jogos.MapPost("/import", Importar);

        app.MapGet("/me/games", MeusJogos).WithTags("Jogos");
    }

    /// <summary>Todos os jogos do bolão (transparência: todo participante vê tudo).</summary>
    private static async Task<IResult> Listar(Guid id, ClaimsPrincipal principal, BolaoDbContext db, Acesso acesso, CancellationToken ct)
    {
        if (await acesso.BolaoAsync(id, principal.UsuarioId(), ct) is null)
            return Acesso.BolaoNaoEncontrado();

        var jogos = await ConsultarJogos(db, j => j.BolaoId == id).ToListAsync(ct);
        return Results.Ok(jogos.OrderBy(j => j.Numero));
    }

    private static async Task<IResult> Cadastrar(
        Guid id, JogoRequest req, ClaimsPrincipal principal, BolaoDbContext db, Acesso acesso, TimeProvider relogio, CancellationToken ct)
    {
        var usuarioId = principal.UsuarioId();
        if (await acesso.BolaoAsync(id, usuarioId, ct) is not { } acessoAoBolao)
            return Acesso.BolaoNaoEncontrado();
        var bolao = acessoAoBolao.Bolao;

        var participacaoId = await MinhaParticipacaoAsync(db, id, usuarioId, ct);
        if (participacaoId is null)
            return Problemas.Regra("participacao_necessaria", "Entre no bolão antes de cadastrar jogos.");
        if (req.Dezenas is null)
            return new Validacao().Erro("dezenas", "Obrigatório.").Resultado();

        var agora = relogio.GetUtcNow();
        if (await ResultadoDoBolao.TravaDosJogosAsync(db, bolao, agora, ct) is { } sorteado)
            return sorteado;
        var chaves = await ChavesDoBolaoAsync(db, id, excetoJogoId: null, ct);
        var validacao = ValidadorDeJogo.Validar(req.Dezenas, bolao.DezenasPorJogo, bolao.PrazoParaJogos, agora, chaves);
        if (!validacao.Valido)
            return JogoInvalido(validacao.Erros);

        BolaoDoGrupo.GarantirQueJogosCabem(chaves.Count, 1);

        var jogo = await AdicionarComProximoNumeroAsync(db, id, numero =>
            new Jogo(id, participacaoId.Value, numero, req.Dezenas, bolao.DezenasPorJogo, agora), ct);

        return Results.Created($"/pools/{id}/games/{jogo.Id}", await ObterAsync(db, jogo.Id, ct));
    }

    private static async Task<IResult> Alterar(
        Guid id, Guid jogoId, JogoRequest req, ClaimsPrincipal principal, BolaoDbContext db, Acesso acesso,
        TimeProvider relogio, CancellationToken ct)
    {
        var usuarioId = principal.UsuarioId();
        if (await acesso.BolaoAsync(id, usuarioId, ct) is not { } acessoAoBolao)
            return Acesso.BolaoNaoEncontrado();
        var bolao = acessoAoBolao.Bolao;

        var jogo = await db.Jogos.SingleOrDefaultAsync(j => j.Id == jogoId && j.BolaoId == id, ct);
        if (jogo is null)
            return Problemas.NaoEncontrado("Jogo não encontrado.");
        if (!acessoAoBolao.PodeOrganizar && !await EhAutorAsync(db, jogo, usuarioId, ct))
            return Problemas.SemPermissao("Só o autor do jogo ou um organizador pode alterá-lo.");
        if (req.Dezenas is null)
            return new Validacao().Erro("dezenas", "Obrigatório.").Resultado();

        var agora = relogio.GetUtcNow();
        if (await ResultadoDoBolao.TravaDosJogosAsync(db, bolao, agora, ct) is { } sorteado)
            return sorteado;
        var chaves = await ChavesDoBolaoAsync(db, id, excetoJogoId: jogoId, ct);
        var validacao = ValidadorDeJogo.Validar(req.Dezenas, bolao.DezenasPorJogo, bolao.PrazoParaJogos, agora, chaves);
        if (!validacao.Valido)
            return JogoInvalido(validacao.Erros);

        jogo.AlterarDezenas(req.Dezenas, bolao.DezenasPorJogo, agora);
        await db.SaveChangesAsync(ct);

        return Results.Ok(await ObterAsync(db, jogo.Id, ct));
    }

    private static async Task<IResult> Remover(
        Guid id, Guid jogoId, ClaimsPrincipal principal, BolaoDbContext db, Acesso acesso, TimeProvider relogio, CancellationToken ct)
    {
        var usuarioId = principal.UsuarioId();
        if (await acesso.BolaoAsync(id, usuarioId, ct) is not { } acessoAoBolao)
            return Acesso.BolaoNaoEncontrado();

        var jogo = await db.Jogos.SingleOrDefaultAsync(j => j.Id == jogoId && j.BolaoId == id, ct);
        if (jogo is null)
            return Problemas.NaoEncontrado("Jogo não encontrado.");
        if (!acessoAoBolao.PodeOrganizar && !await EhAutorAsync(db, jogo, usuarioId, ct))
            return Problemas.SemPermissao("Só o autor do jogo ou um organizador pode removê-lo.");
        var agora = relogio.GetUtcNow();
        if (!acessoAoBolao.Bolao.AceitaJogos(agora))
            return JogoInvalido([ErroDeJogo.PrazoEncerrado]);
        if (await ResultadoDoBolao.TravaDosJogosAsync(db, acessoAoBolao.Bolao, agora, ct) is { } sorteado)
            return sorteado;

        db.Jogos.Remove(jogo);
        await db.SaveChangesAsync(ct);

        return Results.NoContent();
    }

    /// <summary>
    /// Copia jogos do próprio usuário (de outros bolões) para este bolão.
    /// Só entram jogos com a quantidade de dezenas deste bolão; os de outro tamanho e os repetidos são ignorados.
    /// </summary>
    private static async Task<IResult> Importar(
        Guid id, ImportarJogosRequest req, ClaimsPrincipal principal, BolaoDbContext db, Acesso acesso,
        TimeProvider relogio, CancellationToken ct)
    {
        var usuarioId = principal.UsuarioId();
        if (await acesso.BolaoAsync(id, usuarioId, ct) is not { } acessoAoBolao)
            return Acesso.BolaoNaoEncontrado();
        var bolao = acessoAoBolao.Bolao;

        if (req.JogoIds is not { Length: > 0 } ids)
            return new Validacao().Erro("jogoIds", "Informe ao menos um jogo.").Resultado();
        if (ids.Length > MaximoDeJogosPorImportacao)
            return new Validacao().Erro("jogoIds", $"No máximo {MaximoDeJogosPorImportacao} jogos por vez.").Resultado();

        var participacaoId = await MinhaParticipacaoAsync(db, id, usuarioId, ct);
        if (participacaoId is null)
            return Problemas.Regra("participacao_necessaria", "Entre no bolão antes de importar jogos.");

        var agora = relogio.GetUtcNow();
        if (!bolao.AceitaJogos(agora))
            return JogoInvalido([ErroDeJogo.PrazoEncerrado]);
        if (await ResultadoDoBolao.TravaDosJogosAsync(db, bolao, agora, ct) is { } sorteado)
            return sorteado;

        var distintos = ids.Distinct().ToArray();
        var origens = await db.Jogos.AsNoTracking()
            .Where(j => distintos.Contains(j.Id) && j.BolaoId != id)
            .Join(db.Participacoes.Where(p => p.UsuarioId == usuarioId), j => j.ParticipacaoId, p => p.Id, (j, _) => j)
            .ToDictionaryAsync(j => j.Id, ct);

        var chaves = await ChavesDoBolaoAsync(db, id, excetoJogoId: null, ct);
        var existentes = chaves.Count;
        var proximoNumero = await ProximoNumeroAsync(db, id, ct);
        var resultado = new List<ImportacaoResponse>();

        foreach (var jogoId in distintos)
        {
            if (!origens.TryGetValue(jogoId, out var origem))
            {
                resultado.Add(new(jogoId, SituacaoDaImportacao.NaoEncontrado, null));
                continue;
            }
            if (origem.Dezenas.Length != bolao.DezenasPorJogo)
            {
                resultado.Add(new(jogoId, SituacaoDaImportacao.OutroTamanho, null));
                continue;
            }
            if (!chaves.Add(origem.Chave))
            {
                resultado.Add(new(jogoId, SituacaoDaImportacao.Repetido, null));
                continue;
            }

            var copia = new Jogo(id, participacaoId.Value, proximoNumero++, origem.Dezenas, bolao.DezenasPorJogo, agora, copiadoDeJogoId: origem.Id);
            db.Jogos.Add(copia);
            resultado.Add(new(jogoId, SituacaoDaImportacao.Importado, copia.Id));
        }

        BolaoDoGrupo.GarantirQueJogosCabem(existentes, chaves.Count - existentes);
        await db.SaveChangesAsync(ct);
        return Results.Ok(resultado);
    }

    /// <summary>Jogos do usuário em outros bolões, para importar.</summary>
    private static async Task<IResult> MeusJogos(Guid? excludePool, ClaimsPrincipal principal, BolaoDbContext db, CancellationToken ct)
    {
        var usuarioId = principal.UsuarioId();
        var jogos = await db.Participacoes
            .Where(p => p.UsuarioId == usuarioId && (excludePool == null || p.BolaoId != excludePool))
            .Join(db.Jogos, p => p.Id, j => j.ParticipacaoId, (p, j) => j)
            .Join(db.Boloes, j => j.BolaoId, b => b.Id, (j, b) => new { Jogo = j, Bolao = b })
            .OrderByDescending(x => x.Jogo.CriadoEm)
            .Take(500)
            .Select(x => new MeuJogoResponse(
                x.Jogo.Id, x.Bolao.Id, x.Bolao.Nome, x.Bolao.Loteria, x.Bolao.Concurso, x.Jogo.Numero, x.Jogo.Dezenas))
            .ToListAsync(ct);

        return Results.Ok(jogos);
    }

    /// <summary>Jogos com o nome do autor. O filtro é aplicado no Jogo, antes da projeção (que o EF não sabe filtrar).</summary>
    private static IQueryable<JogoResponse> ConsultarJogos(BolaoDbContext db, Expression<Func<Jogo, bool>> filtro) =>
        db.Jogos
            .Where(filtro)
            .Join(db.Participacoes, j => j.ParticipacaoId, p => p.Id, (j, p) => new { Jogo = j, p.UsuarioId })
            .Join(db.Users, x => x.UsuarioId, u => u.Id, (x, u) => new JogoResponse(
                x.Jogo.Id, x.Jogo.Numero, x.Jogo.Dezenas, x.Jogo.Chave,
                x.Jogo.ParticipacaoId, u.Id, u.Nome, x.Jogo.CopiadoDeJogoId, x.Jogo.CriadoEm));

    private static Task<JogoResponse> ObterAsync(BolaoDbContext db, Guid jogoId, CancellationToken ct) =>
        ConsultarJogos(db, j => j.Id == jogoId).SingleAsync(ct);

    private static Task<Guid?> MinhaParticipacaoAsync(BolaoDbContext db, Guid bolaoId, Guid usuarioId, CancellationToken ct) =>
        db.Participacoes.Where(p => p.BolaoId == bolaoId && p.UsuarioId == usuarioId).Select(p => (Guid?)p.Id).SingleOrDefaultAsync(ct);

    private static Task<bool> EhAutorAsync(BolaoDbContext db, Jogo jogo, Guid usuarioId, CancellationToken ct) =>
        db.Participacoes.AnyAsync(p => p.Id == jogo.ParticipacaoId && p.UsuarioId == usuarioId, ct);

    internal static async Task<HashSet<string>> ChavesDoBolaoAsync(BolaoDbContext db, Guid bolaoId, Guid? excetoJogoId, CancellationToken ct) =>
        (await db.Jogos.Where(j => j.BolaoId == bolaoId && j.Id != excetoJogoId).Select(j => j.Chave).ToListAsync(ct)).ToHashSet();

    internal static async Task<int> ProximoNumeroAsync(BolaoDbContext db, Guid bolaoId, CancellationToken ct) =>
        (await db.Jogos.Where(j => j.BolaoId == bolaoId).MaxAsync(j => (int?)j.Numero, ct) ?? 0) + 1;

    /// <summary>
    /// Número sequencial no bolão. Se dois cadastros simultâneos pegarem o mesmo número, o índice único
    /// recusa um deles e ele tenta de novo com o próximo.
    /// </summary>
    private static async Task<Jogo> AdicionarComProximoNumeroAsync(BolaoDbContext db, Guid bolaoId, Func<int, Jogo> criar, CancellationToken ct)
    {
        const int tentativas = 3;
        for (var tentativa = 1; ; tentativa++)
        {
            var jogo = criar(await ProximoNumeroAsync(db, bolaoId, ct));
            db.Jogos.Add(jogo);
            try
            {
                await db.SaveChangesAsync(ct);
                return jogo;
            }
            catch (DbUpdateException ex) when (tentativa < tentativas && ex.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ix_jogos_bolao_id_numero",
            })
            {
                db.Entry(jogo).State = EntityState.Detached;
            }
        }
    }

    internal static IResult JogoInvalido(IEnumerable<ErroDeJogo> erros) =>
        Problemas.Erro(StatusCodes.Status422UnprocessableEntity, "jogo_invalido", "O jogo não pôde ser salvo.",
            new Dictionary<string, object?> { ["erros"] = erros.Select(e => e.ToString()).ToArray() });
}
