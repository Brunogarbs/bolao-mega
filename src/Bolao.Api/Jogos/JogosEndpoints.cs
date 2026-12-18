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

namespace Bolao.Api.Jogos;

public static class JogosEndpoints
{
    /// <summary><c>ParticipacaoId</c>: só no cadastro, para o organizador jogar em nome de alguém (nulo = o próprio).</summary>
    public sealed record JogoRequest(int[]? Dezenas, Guid? ParticipacaoId = null);
    public sealed record ImportarJogosRequest(Guid[]? JogoIds);
    public sealed record ApostadosRequest(Guid[]? JogoIds, bool? Apostado);

    public sealed record JogoResponse(
        Guid Id, int Numero, int[] Dezenas, string Chave,
        Guid ParticipacaoId, Guid? AutorId, string AutorNome, Guid? CopiadoDeJogoId, DateTimeOffset? ApostadoEm);
    public sealed record MeuJogoResponse(
        Guid JogoId, Guid BolaoId, string BolaoNome, Loteria Loteria, int Concurso, int Numero, int[] Dezenas, DateTimeOffset? ApostadoEm);
    public sealed record ImportacaoResponse(Guid JogoId, string Situacao);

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
        jogos.MapPost("", Cadastrar).UmaGravacaoPorVez();
        jogos.MapPut("/{jogoId:guid}", Alterar).UmaGravacaoPorVez();
        jogos.MapDelete("/{jogoId:guid}", Remover).UmaGravacaoPorVez();
        jogos.MapPost("/import", Importar).UmaGravacaoPorVez();
        jogos.MapPut("/played", MarcarApostados).UmaGravacaoPorVez();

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

        Guid? participacaoId;
        if (req.ParticipacaoId is { } deOutro)
        {
            participacaoId = await db.Participacoes.Where(p => p.Id == deOutro && p.BolaoId == id).Select(p => (Guid?)p.Id).SingleOrDefaultAsync(ct);
            if (participacaoId is null)
                return Problemas.Regra("participante_nao_encontrado", "Esta pessoa não participa do bolão.");
            if (!acessoAoBolao.PodeOrganizar && !await db.Participacoes.AnyAsync(p => p.Id == deOutro && p.UsuarioId == usuarioId, ct))
                return Problemas.SemPermissao("Só um organizador pode cadastrar jogos de outras pessoas.");
        }
        else
        {
            participacaoId = await MinhaParticipacaoAsync(db, id, usuarioId, ct);
            if (participacaoId is null)
                return Problemas.Regra("participacao_necessaria", "Entre no bolão antes de cadastrar jogos.");
        }
        if (req.Dezenas is null)
            return new Validacao().Erro("dezenas", "Obrigatório.").Resultado();

        var agora = relogio.GetUtcNow();
        var (jogosNoBolao, recusa) = await ValidarAsync(db, bolao, req.Dezenas, excetoJogoId: null, agora, ct);
        if (recusa is not null)
            return recusa;

        BolaoDoGrupo.GarantirQueJogosCabem(jogosNoBolao, 1);

        var jogo = new Jogo(id, participacaoId.Value, await ProximoNumeroAsync(db, id, ct), req.Dezenas, bolao.DezenasPorJogo, agora);
        db.Jogos.Add(jogo);
        await db.SaveChangesAsync(ct);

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
        if (jogo.Apostado)
            return JogoApostado();
        if (req.Dezenas is null)
            return new Validacao().Erro("dezenas", "Obrigatório.").Resultado();

        var agora = relogio.GetUtcNow();
        var (_, recusa) = await ValidarAsync(db, bolao, req.Dezenas, excetoJogoId: jogoId, agora, ct);
        if (recusa is not null)
            return recusa;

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
        if (jogo.Apostado)
            return JogoApostado();
        var agora = relogio.GetUtcNow();
        if (await ResultadoDoBolao.TravaDosJogosAsync(db, acessoAoBolao.Bolao, agora, ct) is { } travado)
            return travado;

        db.Jogos.Remove(jogo);
        await db.SaveChangesAsync(ct);

        return Results.NoContent();
    }

    /// <summary>
    /// Marca ou desmarca jogos como já apostados na lotérica (um, vários ou todos de uma vez). Só quem organiza, que é
    /// quem registra o bilhete. Vale com prazo encerrado e com resultado: não muda os números, só o controle.
    /// </summary>
    private static async Task<IResult> MarcarApostados(
        Guid id, ApostadosRequest req, ClaimsPrincipal principal, BolaoDbContext db, Acesso acesso, TimeProvider relogio, CancellationToken ct)
    {
        var (acessoAoBolao, recusa) = await acesso.ParaOrganizarAsync(id, principal.UsuarioId(), ct);
        if (acessoAoBolao is null)
            return recusa!;

        var validacao = new Validacao();
        if (req.JogoIds is not { Length: > 0 })
            validacao.Erro("jogoIds", "Informe ao menos um jogo.");
        else if (req.JogoIds.Length > BolaoDoGrupo.MaximoDeJogos)
            validacao.Erro("jogoIds", $"No máximo {BolaoDoGrupo.MaximoDeJogos} jogos por vez.");
        if (req.Apostado is null)
            validacao.Erro("apostado", "Obrigatório.");
        if (!validacao.Valida)
            return validacao.Resultado();

        var ids = req.JogoIds!.Distinct().ToArray();
        var jogos = await db.Jogos.Where(j => j.BolaoId == id && ids.Contains(j.Id)).ToListAsync(ct);
        if (jogos.Count != ids.Length)
            return Problemas.NaoEncontrado("Jogo não encontrado.");

        var agora = relogio.GetUtcNow();
        var apostado = req.Apostado!.Value;
        foreach (var jogo in jogos)
        {
            if (apostado)
                jogo.MarcarApostado(agora);
            else
                jogo.DesmarcarApostado();
        }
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
        if (await ResultadoDoBolao.TravaDosJogosAsync(db, bolao, agora, ct) is { } travado)
            return travado;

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
                resultado.Add(new(jogoId, SituacaoDaImportacao.NaoEncontrado));
                continue;
            }
            if (origem.Dezenas.Length != bolao.DezenasPorJogo)
            {
                resultado.Add(new(jogoId, SituacaoDaImportacao.OutroTamanho));
                continue;
            }
            if (!chaves.Add(origem.Chave))
            {
                resultado.Add(new(jogoId, SituacaoDaImportacao.Repetido));
                continue;
            }

            db.Jogos.Add(new Jogo(id, participacaoId.Value, proximoNumero++, origem.Dezenas, bolao.DezenasPorJogo, agora, copiadoDeJogoId: origem.Id));
            resultado.Add(new(jogoId, SituacaoDaImportacao.Importado));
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
                x.Jogo.Id, x.Bolao.Id, x.Bolao.Nome, x.Bolao.Loteria, x.Bolao.Concurso, x.Jogo.Numero, x.Jogo.Dezenas, x.Jogo.ApostadoEm))
            .ToListAsync(ct);

        return Results.Ok(jogos);
    }

    /// <summary>Jogos com o nome do autor. O filtro é aplicado no Jogo, antes da projeção (que o EF não sabe filtrar).</summary>
    private static IQueryable<JogoResponse> ConsultarJogos(BolaoDbContext db, Expression<Func<Jogo, bool>> filtro) =>
        db.Jogos
            .Where(filtro)
            .Join(db.Participacoes, j => j.ParticipacaoId, p => p.Id, (j, p) => new JogoResponse(
                j.Id, j.Numero, j.Dezenas, j.Chave,
                j.ParticipacaoId, p.UsuarioId, p.Nome ?? db.Users.Where(u => u.Id == p.UsuarioId).Select(u => u.Nome).FirstOrDefault() ?? "", j.CopiadoDeJogoId, j.ApostadoEm));

    private static Task<JogoResponse> ObterAsync(BolaoDbContext db, Guid jogoId, CancellationToken ct) =>
        ConsultarJogos(db, j => j.Id == jogoId).SingleAsync(ct);

    private static Task<Guid?> MinhaParticipacaoAsync(BolaoDbContext db, Guid bolaoId, Guid usuarioId, CancellationToken ct) =>
        db.Participacoes.Where(p => p.BolaoId == bolaoId && p.UsuarioId == usuarioId).Select(p => (Guid?)p.Id).SingleOrDefaultAsync(ct);

    private static Task<bool> EhAutorAsync(BolaoDbContext db, Jogo jogo, Guid usuarioId, CancellationToken ct) =>
        db.Participacoes.AnyAsync(p => p.Id == jogo.ParticipacaoId && p.UsuarioId == usuarioId, ct);

    /// <summary>Trava dos jogos e regras das dezenas. Devolve quantos outros jogos o bolão tem ou a resposta de recusa.</summary>
    private static async Task<(int OutrosJogos, IResult? Recusa)> ValidarAsync(
        BolaoDbContext db, BolaoDoGrupo bolao, int[] dezenas, Guid? excetoJogoId, DateTimeOffset agora, CancellationToken ct)
    {
        if (await ResultadoDoBolao.TravaDosJogosAsync(db, bolao, agora, ct) is { } travado)
            return (0, travado);
        var chaves = await ChavesDoBolaoAsync(db, bolao.Id, excetoJogoId, ct);
        var validacao = ValidadorDeJogo.Validar(dezenas, bolao.DezenasPorJogo, bolao.PrazoParaJogos, agora, chaves);
        return (chaves.Count, validacao.Valido ? null : JogoInvalido(validacao.Erros));
    }

    internal static async Task<HashSet<string>> ChavesDoBolaoAsync(BolaoDbContext db, Guid bolaoId, Guid? excetoJogoId, CancellationToken ct) =>
        (await db.Jogos.Where(j => j.BolaoId == bolaoId && j.Id != excetoJogoId).Select(j => j.Chave).ToListAsync(ct)).ToHashSet();

    /// <summary>Sequencial no bolão. Só vale com a trava do bolão, senão dois cadastros pegariam o mesmo número.</summary>
    internal static async Task<int> ProximoNumeroAsync(BolaoDbContext db, Guid bolaoId, CancellationToken ct) =>
        (await db.Jogos.Where(j => j.BolaoId == bolaoId).MaxAsync(j => (int?)j.Numero, ct) ?? 0) + 1;

    private static IResult JogoApostado() => Problemas.Regra("jogo_apostado", Jogo.MensagemDeApostado);

    internal static IResult JogoInvalido(IEnumerable<ErroDeJogo> erros) =>
        Problemas.Erro(StatusCodes.Status422UnprocessableEntity, "jogo_invalido", "O jogo não pôde ser salvo.",
            new Dictionary<string, object?> { ["erros"] = erros.Select(e => e.ToString()).ToArray() });
}
