using System.Security.Claims;
using Bolao.Api.Autenticacao;
using Bolao.Api.Comum;
using Bolao.Api.Resultados;
using Bolao.Domain.Boloes;
using Bolao.Domain.Grupos;
using Bolao.Domain.Jogos;
using Bolao.Domain.Loterias;
using Bolao.Domain.Pagamentos;
using Bolao.Domain.Participacoes;
using Bolao.Domain.Rateio;
using Bolao.Infra.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Bolao.Api.Boloes;

public static class BoloesEndpoints
{
    public sealed record DadosDoBolaoRequest(
        string? Nome,
        Loteria? Loteria,
        int? Concurso,
        int? DezenasPorJogo,
        decimal? ValorPorPessoa,
        DateTimeOffset? PrazoParaJogos,
        DateTimeOffset? PrazoParaPagamento,
        decimal? PrecoDaApostaSimples,
        bool? ApareceNaBusca,
        Guid? ChaveDeEnvio = null);
    public sealed record MarcarPagamentoRequest(bool? Pago);
    public sealed record InformarPremioRequest(decimal? Valor);
    public sealed record MarcarRecebimentoRequest(bool? Recebeu);

    public sealed record ParticipanteResponse(Guid ParticipacaoId, Guid UsuarioId, string Nome, bool Pagou, DateTimeOffset? PagoEm);
    public sealed record MembroResponse(Guid UsuarioId, string Nome, string Usuario, Papel Papel, DateTimeOffset EntrouEm);
    public sealed record BolaoResumoResponse(
        Guid Id, string Nome, Loteria Loteria, int Concurso, int DezenasPorJogo, decimal ValorPorPessoa,
        DateTimeOffset PrazoParaJogos, Papel MeuPapel, int Participantes, int JogosCadastrados);
    public sealed record BolaoResponse(
        Guid Id, string Codigo, bool ApareceNaBusca, string Nome, Loteria Loteria, int Concurso, int DezenasPorJogo,
        decimal PrecoDaApostaSimples, decimal PrecoPorJogo, decimal ValorPorPessoa,
        DateTimeOffset PrazoParaJogos, DateTimeOffset PrazoParaPagamento, bool AceitaJogos,
        Papel MeuPapel, bool PossoExcluir, bool TemPix, Guid? MinhaParticipacaoId,
        IReadOnlyList<MembroResponse> Membros,
        IReadOnlyList<ParticipanteResponse> Participantes, int Pagantes, decimal Arrecadado,
        long JogosQueCabem, decimal Sobra, int JogosCadastrados, decimal? ValorDoPremio);
    public sealed record ParticipacaoResponse(Guid Id, Guid BolaoId, Guid UsuarioId, bool Pagou);
    public sealed record ParteResponse(Guid ParticipacaoId, string Nome, decimal Valor, DateTimeOffset? RecebidoEm);
    public sealed record NaoPaganteResponse(Guid ParticipacaoId, string Nome);
    public sealed record RateioResponse(
        decimal ValorTotalRecebido, int Pagantes, decimal ValorPorPessoa, decimal Sobra,
        IReadOnlyList<ParteResponse> Partes, IReadOnlyList<NaoPaganteResponse> NaoPagantes, string Aviso);

    private const string AvisoTributario =
        "O app só calcula a divisão. Repassar prêmio entre participantes pode ter efeito tributário: consulte um contador.";

    public static void MapBoloes(this IEndpointRouteBuilder app)
    {
        app.MapGet("/pools", Listar).WithTags("Bolões");
        app.MapPost("/pools", Criar).WithTags("Bolões");

        var bolao = app.MapGroup("/pools/{id:guid}").WithTags("Bolões");
        bolao.MapGet("", Resumo);
        bolao.MapPut("", Editar).UmaGravacaoPorVez();
        bolao.MapDelete("", Excluir).UmaGravacaoPorVez();
        bolao.MapPost("/shares", Entrar).UmaGravacaoPorVez();
        bolao.MapPatch("/shares/{participacaoId:guid}", MarcarPagamento).UmaGravacaoPorVez();
        bolao.MapPut("/prize", InformarPremio).UmaGravacaoPorVez();
        bolao.MapGet("/split", Rateio);
        bolao.MapPatch("/split/{participacaoId:guid}", MarcarRecebimento).UmaGravacaoPorVez();
    }

    /// <summary>Bolões em que o usuário está, do prazo mais distante para o mais antigo.</summary>
    private static async Task<IResult> Listar(ClaimsPrincipal principal, BolaoDbContext db, CancellationToken ct)
    {
        var usuarioId = principal.UsuarioId();
        var boloes = await db.MembrosDoGrupo
            .Where(m => m.UsuarioId == usuarioId)
            .Join(db.Boloes, m => m.GrupoId, b => b.GrupoId, (m, b) => new { Bolao = b, m.Papel })
            .OrderByDescending(x => x.Bolao.PrazoParaJogos)
            .Select(x => new BolaoResumoResponse(
                x.Bolao.Id, x.Bolao.Nome, x.Bolao.Loteria, x.Bolao.Concurso, x.Bolao.DezenasPorJogo, x.Bolao.ValorPorPessoa,
                x.Bolao.PrazoParaJogos, x.Papel,
                db.Participacoes.Count(p => p.BolaoId == x.Bolao.Id),
                db.Jogos.Count(j => j.BolaoId == x.Bolao.Id)))
            .ToListAsync(ct);

        return Results.Ok(boloes);
    }

    /// <summary>Cria o bolão e, junto, o grupo com as pessoas dele (o criador é o dono).</summary>
    private static async Task<IResult> Criar(
        DadosDoBolaoRequest req, ClaimsPrincipal principal, BolaoDbContext db, TimeProvider relogio, CancellationToken ct)
    {
        var usuarioId = principal.UsuarioId();
        var validacao = Validar(req);
        if (!validacao.Valida)
            return validacao.Resultado();

        // Sem valor informado, usa o preço vigente da tabela de configuração.
        var precoDaApostaSimples = req.PrecoDaApostaSimples ?? await PrecoVigenteAsync(db, req.Loteria!.Value, ct);
        if (precoDaApostaSimples is null)
            return PrecoNaoConfigurado();

        // Trava a linha da pessoa até gravar: pedidos simultâneos contariam o mesmo total e passariam do teto.
        await using var transacao = await db.Database.BeginTransactionAsync(ct);
        await db.TravarPessoaAsync(usuarioId, ct);
        if (req.ChaveDeEnvio is { } chave && await db.Boloes.Where(b => b.CriadoPorId == usuarioId && b.ChaveDeEnvio == chave)
                .Select(b => (Guid?)b.Id).SingleOrDefaultAsync(ct) is { } jaCriado)
            return Results.Ok(new { Id = jaCriado });
        BolaoDoGrupo.GarantirQuePodeCriarMais(await db.Boloes.CountAsync(b => b.CriadoPorId == usuarioId, ct));

        var agora = relogio.GetUtcNow();
        var grupo = Grupo.Criar(req.Nome!, usuarioId, agora);
        var bolao = BolaoDoGrupo.Criar(
            grupo.Id, req.Nome!, req.Loteria!.Value, req.Concurso!.Value, req.DezenasPorJogo!.Value,
            precoDaApostaSimples.Value, req.ValorPorPessoa!.Value, req.PrazoParaJogos!.Value, req.PrazoParaPagamento!.Value,
            usuarioId, agora, req.ApareceNaBusca ?? false, req.ChaveDeEnvio);
        db.Grupos.Add(grupo);
        db.Boloes.Add(bolao);
        await db.SaveChangesAsync(ct);
        await transacao.CommitAsync(ct);

        return Results.Created($"/pools/{bolao.Id}", new { bolao.Id });
    }

    /// <summary>Organizador corrige os dados do bolão (nome, concurso, prazos...). As travas estão em BolaoDoGrupo.Editar.</summary>
    private static async Task<IResult> Editar(
        Guid id, DadosDoBolaoRequest req, ClaimsPrincipal principal, BolaoDbContext db, Acesso acesso, TimeProvider relogio, CancellationToken ct)
    {
        if (await acesso.BolaoAsync(id, principal.UsuarioId(), ct, rastrear: true) is not { } acessoAoBolao)
            return Acesso.BolaoNaoEncontrado();
        if (!acessoAoBolao.PodeOrganizar)
            return Acesso.SomenteOrganizador();
        var validacao = Validar(req);
        if (!validacao.Valida)
            return validacao.Resultado();

        // Sem preço informado, mantém o do bolão; se trocou de loteria, usa o vigente dela.
        var bolao = acessoAoBolao.Bolao;
        var precoDaApostaSimples = req.PrecoDaApostaSimples
            ?? (req.Loteria == bolao.Loteria ? bolao.PrecoDaApostaSimples : await PrecoVigenteAsync(db, req.Loteria!.Value, ct));
        if (precoDaApostaSimples is null)
            return PrecoNaoConfigurado();

        var dados = new DadosDoBolao(
            req.Nome!, req.Loteria!.Value, req.Concurso!.Value, req.DezenasPorJogo!.Value, precoDaApostaSimples.Value,
            req.ValorPorPessoa!.Value, req.PrazoParaJogos!.Value, req.PrazoParaPagamento!.Value,
            req.ApareceNaBusca ?? bolao.ApareceNaBusca);
        bolao.Editar(
            dados,
            temJogos: await db.Jogos.AnyAsync(j => j.BolaoId == id, ct),
            temPagantes: await db.Participacoes.AnyAsync(p => p.BolaoId == id && p.PagoEm != null, ct),
            resultadoAtual: (await ResultadoDoBolao.ObterAsync(db, bolao, ct)).QueVale,
            resultadoDoNovo: (await ResultadoDoBolao.ObterAsync(db, id, dados.Loteria, dados.Concurso, ct)).QueVale,
            relogio.GetUtcNow());
        (await db.Grupos.SingleAsync(g => g.Id == bolao.GrupoId, ct)).Renomear(bolao.Nome);
        await db.SaveChangesAsync(ct);

        return Results.NoContent();
    }

    private static Validacao Validar(DadosDoBolaoRequest req) => new Validacao()
        .Texto("nome", req.Nome, BolaoDoGrupo.TamanhoMaximoDoNome)
        .Obrigatorio("loteria", req.Loteria)
        .Obrigatorio("concurso", req.Concurso)
        .Obrigatorio("dezenasPorJogo", req.DezenasPorJogo)
        .Obrigatorio("valorPorPessoa", req.ValorPorPessoa)
        .Obrigatorio("prazoParaJogos", req.PrazoParaJogos)
        .Obrigatorio("prazoParaPagamento", req.PrazoParaPagamento);

    private static Task<decimal?> PrecoVigenteAsync(BolaoDbContext db, Loteria loteria, CancellationToken ct) =>
        db.PrecosDaAposta.Where(p => p.Loteria == loteria).Select(p => (decimal?)p.PrecoDaApostaSimples).SingleOrDefaultAsync(ct);

    private static IResult PrecoNaoConfigurado() =>
        Problemas.Regra("preco_nao_configurado", "Não há preço de aposta configurado para esta loteria; informe precoDaApostaSimples.");

    /// <summary>
    /// Exclui o bolão com tudo que é dele (pessoas, convites, participações, jogos e comprovantes). Só o criador.
    /// O resultado do concurso fica, porque é compartilhado com outros bolões.
    /// </summary>
    private static async Task<IResult> Excluir(
        Guid id, ClaimsPrincipal principal, BolaoDbContext db, Acesso acesso, CancellationToken ct)
    {
        var usuarioId = principal.UsuarioId();
        if (await acesso.BolaoAsync(id, usuarioId, ct, rastrear: true) is not { } acessoAoBolao)
            return Acesso.BolaoNaoEncontrado();
        if (!acessoAoBolao.Bolao.PodeSerExcluidoPor(usuarioId))
            return Problemas.SemPermissao("Só quem criou o bolão pode excluí-lo.");

        db.Boloes.Remove(acessoAoBolao.Bolao);
        db.Grupos.Remove(await db.Grupos.SingleAsync(g => g.Id == acessoAoBolao.Bolao.GrupoId, ct));
        await db.SaveChangesAsync(ct);

        return Results.NoContent();
    }

    /// <summary>Bolão com resumo: pessoas, participantes, pagos, arrecadado, jogos que cabem e sobra.</summary>
    private static async Task<IResult> Resumo(
        Guid id, ClaimsPrincipal principal, BolaoDbContext db, Acesso acesso, TimeProvider relogio, CancellationToken ct)
    {
        var usuarioId = principal.UsuarioId();
        if (await acesso.BolaoAsync(id, usuarioId, ct) is not { } acessoAoBolao)
            return Acesso.BolaoNaoEncontrado();
        var bolao = acessoAoBolao.Bolao;

        var participantes = await db.Participacoes
            .Where(p => p.BolaoId == id)
            .Join(db.Users, p => p.UsuarioId, u => u.Id, (p, u) => new { p.Id, p.UsuarioId, u.Nome, p.PagoEm })
            .OrderBy(p => p.Nome)
            .ToListAsync(ct);
        var membros = await db.MembrosDoGrupo
            .Where(m => m.GrupoId == bolao.GrupoId)
            .Join(db.Users, m => m.UsuarioId, u => u.Id, (m, u) => new { u.Id, u.Nome, u.UserName, m.Papel, m.EntrouEm })
            .OrderBy(m => m.Nome)
            .Select(m => new MembroResponse(m.Id, m.Nome, m.UserName!, m.Papel, m.EntrouEm))
            .ToListAsync(ct);
        var jogos = await db.Jogos.CountAsync(j => j.BolaoId == id, ct);

        var pagantes = participantes.Count(p => p.PagoEm is not null);
        var arrecadado = Arrecadacao.Total(bolao.ValorPorPessoa, pagantes);
        var capacidade = CapacidadeDoBolao.Calcular(arrecadado, bolao.PrecoPorJogo);

        return Results.Ok(new BolaoResponse(
            bolao.Id, bolao.Codigo, bolao.ApareceNaBusca, bolao.Nome, bolao.Loteria, bolao.Concurso, bolao.DezenasPorJogo,
            bolao.PrecoDaApostaSimples, bolao.PrecoPorJogo, bolao.ValorPorPessoa,
            bolao.PrazoParaJogos, bolao.PrazoParaPagamento, bolao.AceitaJogos(relogio.GetUtcNow()),
            acessoAoBolao.Papel, bolao.PodeSerExcluidoPor(usuarioId), bolao.ChavePix is not null, participantes.FirstOrDefault(p => p.UsuarioId == usuarioId)?.Id,
            membros,
            participantes.Select(p => new ParticipanteResponse(p.Id, p.UsuarioId, p.Nome, p.PagoEm is not null, p.PagoEm)).ToList(),
            pagantes, arrecadado, capacidade.Jogos, capacidade.Sobra,
            JogosCadastrados: jogos,
            bolao.ValorDoPremio));
    }

    /// <summary>O usuário logado entra no bolão (valor único por pessoa). Idempotente.</summary>
    private static async Task<IResult> Entrar(
        Guid id, ClaimsPrincipal principal, BolaoDbContext db, Acesso acesso, TimeProvider relogio, CancellationToken ct)
    {
        var usuarioId = principal.UsuarioId();
        if (await acesso.BolaoAsync(id, usuarioId, ct) is not { } acessoAoBolao)
            return Acesso.BolaoNaoEncontrado();

        var existente = await db.Participacoes.AsNoTracking().SingleOrDefaultAsync(p => p.BolaoId == id && p.UsuarioId == usuarioId, ct);
        if (existente is not null)
            return Results.Ok(ParaResponse(existente));

        var agora = relogio.GetUtcNow();
        if (agora >= acessoAoBolao.Bolao.PrazoParaPagamento)
            return Problemas.Regra("prazo_encerrado", "O prazo para entrar neste bolão já acabou.");

        var participacao = new Participacao(id, usuarioId, agora);
        db.Participacoes.Add(participacao);
        await db.SaveChangesAsync(ct);

        return Results.Created($"/pools/{id}", ParaResponse(participacao));
    }

    private static async Task<IResult> MarcarPagamento(
        Guid id, Guid participacaoId, MarcarPagamentoRequest req, ClaimsPrincipal principal,
        BolaoDbContext db, Acesso acesso, TimeProvider relogio, CancellationToken ct)
    {
        if (await acesso.BolaoAsync(id, principal.UsuarioId(), ct) is not { } acessoAoBolao)
            return Acesso.BolaoNaoEncontrado();
        if (!acessoAoBolao.PodeOrganizar)
            return Acesso.SomenteOrganizador();
        if (req.Pago is null)
            return new Validacao().Erro("pago", "Obrigatório.").Resultado();

        var participacao = await db.Participacoes.SingleOrDefaultAsync(p => p.Id == participacaoId && p.BolaoId == id, ct);
        if (participacao is null)
            return Problemas.NaoEncontrado("Participação não encontrada.");

        if (req.Pago.Value)
            participacao.MarcarPago(relogio.GetUtcNow());
        else
            participacao.DesmarcarPago();
        await db.SaveChangesAsync(ct);

        return Results.Ok(ParaResponse(participacao));
    }

    private static async Task<IResult> InformarPremio(
        Guid id, InformarPremioRequest req, ClaimsPrincipal principal, BolaoDbContext db, Acesso acesso,
        TimeProvider relogio, CancellationToken ct)
    {
        if (await acesso.BolaoAsync(id, principal.UsuarioId(), ct, rastrear: true) is not { } acessoAoBolao)
            return Acesso.BolaoNaoEncontrado();
        if (!acessoAoBolao.PodeOrganizar)
            return Acesso.SomenteOrganizador();
        if (req.Valor is null)
            return new Validacao().Erro("valor", "Obrigatório.").Resultado();

        acessoAoBolao.Bolao.InformarPremio(req.Valor.Value, relogio.GetUtcNow());
        await db.SaveChangesAsync(ct);

        return Results.NoContent();
    }

    /// <summary>Rateio por pessoa: valor total ÷ pagantes, truncado no centavo, com a sobra.</summary>
    private static async Task<IResult> Rateio(
        Guid id, ClaimsPrincipal principal, BolaoDbContext db, Acesso acesso, CancellationToken ct)
    {
        if (await acesso.BolaoAsync(id, principal.UsuarioId(), ct) is not { } acessoAoBolao)
            return Acesso.BolaoNaoEncontrado();
        if (acessoAoBolao.Bolao.ValorDoPremio is not { } valorDoPremio)
            return Problemas.Conflito("premio_nao_informado", "O organizador ainda não informou o valor do prêmio.");

        var participacoes = await db.Participacoes
            .Where(p => p.BolaoId == id)
            .Join(db.Users, p => p.UsuarioId, u => u.Id, (p, u) => new { p.Id, u.Nome, p.PagoEm, p.PremioRecebidoEm })
            .OrderBy(p => p.Nome)
            .ToListAsync(ct);

        var rateio = CalculadoraDeRateio.Calcular(
            valorDoPremio, participacoes.Select(p => new ParticipanteNoRateio(p.Id, p.PagoEm is not null)));
        var porId = participacoes.ToDictionary(p => p.Id);

        return Results.Ok(new RateioResponse(
            rateio.ValorTotalRecebido, rateio.Pagantes, rateio.ValorPorPessoa, rateio.Sobra,
            rateio.Partes.Select(p => new ParteResponse(p.ParticipacaoId, porId[p.ParticipacaoId].Nome, p.Valor, porId[p.ParticipacaoId].PremioRecebidoEm)).ToList(),
            rateio.NaoPagantes.Select(id => new NaoPaganteResponse(id, porId[id].Nome)).ToList(),
            AvisoTributario));
    }

    private static async Task<IResult> MarcarRecebimento(
        Guid id, Guid participacaoId, MarcarRecebimentoRequest req, ClaimsPrincipal principal,
        BolaoDbContext db, Acesso acesso, TimeProvider relogio, CancellationToken ct)
    {
        if (await acesso.BolaoAsync(id, principal.UsuarioId(), ct) is not { } acessoAoBolao)
            return Acesso.BolaoNaoEncontrado();
        if (!acessoAoBolao.PodeOrganizar)
            return Acesso.SomenteOrganizador();
        if (acessoAoBolao.Bolao.ValorDoPremio is null)
            return Problemas.Conflito("premio_nao_informado", "Informe o valor do prêmio antes de registrar recebimentos.");
        if (req.Recebeu is null)
            return new Validacao().Erro("recebeu", "Obrigatório.").Resultado();

        var participacao = await db.Participacoes.SingleOrDefaultAsync(p => p.Id == participacaoId && p.BolaoId == id, ct);
        if (participacao is null)
            return Problemas.NaoEncontrado("Participação não encontrada.");

        if (req.Recebeu.Value)
            participacao.MarcarPremioRecebido(relogio.GetUtcNow());
        else
            participacao.DesmarcarPremioRecebido();
        await db.SaveChangesAsync(ct);

        return Results.NoContent();
    }

    private static ParticipacaoResponse ParaResponse(Participacao p) => new(p.Id, p.BolaoId, p.UsuarioId, p.Pagou);
}
