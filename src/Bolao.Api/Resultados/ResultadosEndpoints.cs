using System.Security.Claims;
using Bolao.Api.Autenticacao;
using Bolao.Api.Comum;
using Bolao.Domain.Boloes;
using Bolao.Domain.Conferencia;
using Bolao.Domain.Loterias;
using Bolao.Domain.Resultados;
using Bolao.Infra.Persistencia;
using Bolao.Infra.Resultados;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Bolao.Api.Resultados;

public static class ResultadosEndpoints
{
    public sealed record InformarResultadoRequest(int[]? Dezenas, DateOnly? DataDoSorteio);

    public sealed record ResultadoResponse(Loteria Loteria, int Concurso, int[] Dezenas, FonteDoResultado Fonte, DateOnly? DataDoSorteio, DateTimeOffset RegistradoEm);
    public sealed record JogoConferidoResponse(
        Guid JogoId, int Numero, Guid AutorId, string AutorNome, IReadOnlyList<int> Dezenas, IReadOnlyList<int> DezenasAcertadas,
        int Acertos, long Senas, long Quinas, long Quadras);
    public sealed record TotaisResponse(long Senas, long Quinas, long Quadras);
    public sealed record ConferenciaResponse(
        ResultadoResponse Resultado, IReadOnlyList<JogoConferidoResponse> Jogos, TotaisResponse Totais,
        bool PossoCorrigir, bool PossoLimpar, bool SorteadoAntesDoPrazo);
    public enum SituacaoDaBusca
    {
        Encontrado, NaoSorteado, Falhou,
        /// <summary>O concurso já tinha sido sorteado quando o prazo dos jogos ainda corria: número errado, nada é gravado.</summary>
        SorteadoAntesDoPrazo,
        /// <summary>A reserva traz outras dezenas, mas vale a correção que um organizador fez.</summary>
        CorrecaoMantida,
    }
    public sealed record BuscaResponse(SituacaoDaBusca Situacao, DateOnly? DataDoSorteio = null);

    public static void MapResultados(this IEndpointRouteBuilder app)
    {
        app.MapGet("/draws/{loteria}/{concurso:int}", Obter).AllowAnonymous().WithTags("Resultados");

        var bolao = app.MapGroup("/pools/{id:guid}").WithTags("Resultados");
        bolao.MapPut("/result", InformarManualmente);
        bolao.MapDelete("/result", Limpar);
        bolao.MapPost("/result/official", BuscarOficial);
        bolao.MapGet("/check", Conferir);
    }

    /// <summary>Resultado já gravado do concurso. Rota pública: não consulta a Caixa.</summary>
    private static async Task<IResult> Obter(string loteria, int concurso, BolaoDbContext db, CancellationToken ct)
    {
        if (!Enum.TryParse<Loteria>(loteria, ignoreCase: true, out var loteriaValida) || !Enum.IsDefined(loteriaValida))
            return Problemas.NaoEncontrado($"Loteria desconhecida. Use: {string.Join(", ", Enum.GetNames<Loteria>())}.");

        var resultado = await db.Resultados.AsNoTracking().SingleOrDefaultAsync(r => r.Loteria == loteriaValida && r.Concurso == concurso, ct);
        return resultado is null
            ? Problemas.Erro(StatusCodes.Status404NotFound, "resultado_indisponivel", "Resultado ainda não disponível para este concurso.")
            : Results.Ok(ParaResponse(resultado));
    }

    /// <summary>Organizador digita as dezenas sorteadas do concurso do bolão.</summary>
    private static async Task<IResult> InformarManualmente(
        Guid id, InformarResultadoRequest req, ClaimsPrincipal principal, BolaoDbContext db, Acesso acesso,
        TimeProvider relogio, CancellationToken ct)
    {
        var usuarioId = principal.UsuarioId();
        if (await acesso.BolaoAsync(id, usuarioId, ct) is not { } acessoAoBolao)
            return Acesso.BolaoNaoEncontrado();
        if (!acessoAoBolao.PodeOrganizar)
            return Acesso.SomenteOrganizador();
        if (req.Dezenas is null)
            return new Validacao().Erro("dezenas", "Obrigatório.").Resultado();

        var bolao = acessoAoBolao.Bolao;
        var agora = relogio.GetUtcNow();
        var resultado = await db.Resultados.SingleOrDefaultAsync(r => r.Loteria == bolao.Loteria && r.Concurso == bolao.Concurso, ct);
        if (resultado is null)
        {
            resultado = Resultado.InformadoManualmente(bolao.Loteria, bolao.Concurso, req.Dezenas, usuarioId, agora, req.DataDoSorteio);
            db.Resultados.Add(resultado);
        }
        else
        {
            resultado.InformarManualmente(req.Dezenas, usuarioId, agora, req.DataDoSorteio);
        }

        await db.SaveChangesAsync(ct);
        return Results.Ok(ParaResponse(resultado));
    }

    /// <summary>Apaga o resultado digitado. Como ele é do concurso, some de todos os bolões que o usam.</summary>
    private static async Task<IResult> Limpar(Guid id, ClaimsPrincipal principal, BolaoDbContext db, Acesso acesso, CancellationToken ct)
    {
        var usuarioId = principal.UsuarioId();
        if (await acesso.BolaoAsync(id, usuarioId, ct) is not { } acessoAoBolao)
            return Acesso.BolaoNaoEncontrado();
        if (!acessoAoBolao.PodeOrganizar)
            return Acesso.SomenteOrganizador();

        if (await DoConcurso(db, acessoAoBolao.Bolao).SingleOrDefaultAsync(ct) is { } resultado)
        {
            resultado.GarantirQuePodeSerLimpoPor(usuarioId);
            db.Resultados.Remove(resultado);
            await db.SaveChangesAsync(ct);
        }
        return Results.NoContent();
    }

    /// <summary>
    /// Procura o resultado na Caixa (ou na reserva, se ela não responder) e grava por concurso: vale para todos os bolões dele e substitui o
    /// digitado. Qualquer pessoa do bolão pode pedir; a consulta é guardada por alguns minutos.
    /// </summary>
    private static async Task<IResult> BuscarOficial(
        Guid id, ClaimsPrincipal principal, BolaoDbContext db, Acesso acesso, IConsultaDeResultados caixa, TimeProvider relogio, CancellationToken ct)
    {
        if (await acesso.BolaoAsync(id, principal.UsuarioId(), ct) is not { } acessoAoBolao)
            return Acesso.BolaoNaoEncontrado();

        var bolao = acessoAoBolao.Bolao;
        if (await DoConcurso(db, bolao).AnyAsync(r => r.Fonte == FonteDoResultado.Api, ct))
            return Results.Ok(new BuscaResponse(SituacaoDaBusca.Encontrado));

        var consultado = await caixa.ConsultarAsync(bolao.Concurso);
        if (consultado.Situacao != SituacaoDaConsulta.Encontrado)
            return Results.Ok(new BuscaResponse(consultado.Situacao == SituacaoDaConsulta.NaoSorteado ? SituacaoDaBusca.NaoSorteado : SituacaoDaBusca.Falhou));
        // O que foi buscado não pode ser limpo, então não grava o de um concurso que claramente não é o deste bolão.
        if (consultado.DataDoSorteio is { } sorteio && bolao.SorteadoAntesDoPrazo(sorteio))
            return Results.Ok(new BuscaResponse(SituacaoDaBusca.SorteadoAntesDoPrazo, sorteio));

        var agora = relogio.GetUtcNow();
        var oficial = consultado.Fonte == FonteDoResultado.Api;
        var registrado = await DoConcurso(db, bolao).SingleOrDefaultAsync(ct);
        if (registrado is null)
            db.Resultados.Add(oficial
                ? Resultado.ObtidoDaApi(bolao.Loteria, bolao.Concurso, consultado.Dezenas, agora, consultado.DataDoSorteio)
                : Resultado.ObtidoDaReserva(bolao.Loteria, bolao.Concurso, consultado.Dezenas, agora, consultado.DataDoSorteio));
        else if (oficial)
            registrado.AtualizarPelaApi(consultado.Dezenas, agora, consultado.DataDoSorteio);
        else if (!registrado.AtualizarPelaReserva(consultado.Dezenas, agora, consultado.DataDoSorteio))
            return Results.Ok(new BuscaResponse(SituacaoDaBusca.CorrecaoMantida, consultado.DataDoSorteio));
        try
        {
            await db.SaveChangesAsync(ct);
        }
        // Duas pessoas abriram ao mesmo tempo e a outra gravou primeiro: o resultado já está lá.
        catch (DbUpdateException ex) when (ex is DbUpdateConcurrencyException
            || ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
        }
        return Results.Ok(new BuscaResponse(SituacaoDaBusca.Encontrado, consultado.DataDoSorteio));
    }

    private static IQueryable<Resultado> DoConcurso(BolaoDbContext db, BolaoDoGrupo bolao) =>
        db.Resultados.Where(r => r.Loteria == bolao.Loteria && r.Concurso == bolao.Concurso);

    /// <summary>Jogos do bolão ordenados por acertos (desc.) e número, com as faixas ganhas.</summary>
    private static async Task<IResult> Conferir(
        Guid id, ClaimsPrincipal principal, BolaoDbContext db, Acesso acesso, CancellationToken ct)
    {
        var usuarioId = principal.UsuarioId();
        if (await acesso.BolaoAsync(id, usuarioId, ct) is not { } acessoAoBolao)
            return Acesso.BolaoNaoEncontrado();

        var bolao = acessoAoBolao.Bolao;
        var resultado = await db.Resultados.AsNoTracking()
            .SingleOrDefaultAsync(r => r.Loteria == bolao.Loteria && r.Concurso == bolao.Concurso, ct);
        if (resultado is null)
            return Problemas.Erro(StatusCodes.Status404NotFound, "resultado_indisponivel", "O resultado deste concurso ainda não foi informado.");

        var jogos = await db.Jogos
            .Where(j => j.BolaoId == id)
            .Join(db.Participacoes, j => j.ParticipacaoId, p => p.Id, (j, p) => new { Jogo = j, p.UsuarioId })
            .Join(db.Users, x => x.UsuarioId, u => u.Id, (x, u) => new { x.Jogo.Id, x.Jogo.Numero, x.Jogo.Dezenas, u.Nome, AutorId = u.Id })
            .ToListAsync(ct);

        var porNumero = jogos.ToDictionary(j => j.Numero);
        var conferidos = Conferidor.Conferir(jogos.Select(j => new JogoParaConferir(j.Numero, j.Dezenas)), resultado.ParaConferencia());

        var resposta = conferidos.Select(c => new JogoConferidoResponse(
            porNumero[c.Numero].Id, c.Numero, porNumero[c.Numero].AutorId, porNumero[c.Numero].Nome, c.Dezenas, c.DezenasAcertadas,
            c.Acertos, c.Faixas.Senas, c.Faixas.Quinas, c.Faixas.Quadras)).ToList();

        return Results.Ok(new ConferenciaResponse(
            ParaResponse(resultado),
            resposta,
            new TotaisResponse(resposta.Sum(j => j.Senas), resposta.Sum(j => j.Quinas), resposta.Sum(j => j.Quadras)),
            PossoCorrigir: acessoAoBolao.PodeOrganizar && resultado.PodeSerCorrigidoPor(usuarioId),
            PossoLimpar: acessoAoBolao.PodeOrganizar && resultado.PodeSerLimpoPor(usuarioId),
            SorteadoAntesDoPrazo: resultado.DataDoSorteio is { } data && bolao.SorteadoAntesDoPrazo(data)));
    }

    private static ResultadoResponse ParaResponse(Resultado r) =>
        new(r.Loteria, r.Concurso, r.Dezenas, r.Fonte, r.DataDoSorteio, r.RegistradoEm);
}
