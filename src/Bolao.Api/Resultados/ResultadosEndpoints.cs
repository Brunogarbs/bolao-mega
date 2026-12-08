using System.Security.Claims;
using Bolao.Api.Autenticacao;
using Bolao.Api.Comum;
using Bolao.Domain.Conferencia;
using Bolao.Domain.Loterias;
using Bolao.Domain.Resultados;
using Bolao.Infra.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Bolao.Api.Resultados;

public static class ResultadosEndpoints
{
    public sealed record InformarResultadoRequest(int[]? Dezenas, DateOnly? DataDoSorteio);

    public sealed record ResultadoResponse(Loteria Loteria, int Concurso, int[] Dezenas, FonteDoResultado Fonte, DateOnly? DataDoSorteio, DateTimeOffset RegistradoEm);
    public sealed record JogoConferidoResponse(
        Guid JogoId, int Numero, string AutorNome, IReadOnlyList<int> Dezenas, IReadOnlyList<int> DezenasAcertadas,
        int Acertos, long Senas, long Quinas, long Quadras);
    public sealed record TotaisResponse(long Senas, long Quinas, long Quadras);
    public sealed record ConferenciaResponse(
        ResultadoResponse Resultado, IReadOnlyList<JogoConferidoResponse> Jogos, TotaisResponse Totais, int JogosParaAjusteNaoConferidos);

    public static void MapResultados(this IEndpointRouteBuilder app)
    {
        app.MapGet("/draws/{loteria}/{concurso:int}", Obter).AllowAnonymous().WithTags("Resultados");

        var bolao = app.MapGroup("/pools/{id:guid}").WithTags("Resultados");
        bolao.MapPut("/result", InformarManualmente);
        bolao.MapGet("/check", Conferir);
    }

    /// <summary>Resultado do concurso no cache local. (A busca automática no portal da Caixa ainda não existe.)</summary>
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

    /// <summary>Jogos do bolão ordenados por acertos (desc.) e número, com as faixas ganhas.</summary>
    private static async Task<IResult> Conferir(
        Guid id, ClaimsPrincipal principal, BolaoDbContext db, Acesso acesso, CancellationToken ct)
    {
        if (await acesso.BolaoAsync(id, principal.UsuarioId(), ct) is not { } acessoAoBolao)
            return Acesso.BolaoNaoEncontrado();

        var bolao = acessoAoBolao.Bolao;
        var resultado = await db.Resultados.AsNoTracking()
            .SingleOrDefaultAsync(r => r.Loteria == bolao.Loteria && r.Concurso == bolao.Concurso, ct);
        if (resultado is null)
            return Problemas.Erro(StatusCodes.Status404NotFound, "resultado_indisponivel", "O resultado deste concurso ainda não foi informado.");

        var jogos = await db.Jogos
            .Where(j => j.BolaoId == id)
            .Join(db.Participacoes, j => j.ParticipacaoId, p => p.Id, (j, p) => new { Jogo = j, p.UsuarioId })
            .Join(db.Users, x => x.UsuarioId, u => u.Id, (x, u) => new { x.Jogo.Id, x.Jogo.Numero, x.Jogo.Dezenas, x.Jogo.PrecisaDeAjuste, u.Nome })
            .ToListAsync(ct);

        // Jogos marcados para ajuste não foram apostados como válidos: ficam fora da conferência.
        var validos = jogos.Where(j => !j.PrecisaDeAjuste).ToList();
        var porNumero = validos.ToDictionary(j => j.Numero);
        var conferidos = Conferidor.Conferir(validos.Select(j => new JogoParaConferir(j.Numero, j.Dezenas)), resultado.ParaConferencia());

        var resposta = conferidos.Select(c => new JogoConferidoResponse(
            porNumero[c.Numero].Id, c.Numero, porNumero[c.Numero].Nome, c.Dezenas, c.DezenasAcertadas,
            c.Acertos, c.Faixas.Senas, c.Faixas.Quinas, c.Faixas.Quadras)).ToList();

        return Results.Ok(new ConferenciaResponse(
            ParaResponse(resultado),
            resposta,
            new TotaisResponse(resposta.Sum(j => j.Senas), resposta.Sum(j => j.Quinas), resposta.Sum(j => j.Quadras)),
            JogosParaAjusteNaoConferidos: jogos.Count - validos.Count));
    }

    private static ResultadoResponse ParaResponse(Resultado r) =>
        new(r.Loteria, r.Concurso, r.Dezenas, r.Fonte, r.DataDoSorteio, r.RegistradoEm);
}
