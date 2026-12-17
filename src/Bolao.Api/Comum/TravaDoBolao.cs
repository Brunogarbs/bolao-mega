using Bolao.Infra.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Bolao.Api.Comum;

/// <summary>
/// Uma gravação por vez em cada bolão. As regras leem e depois gravam ("ninguém pagou, então pode sair"): sem isto, dois
/// pedidos simultâneos leriam o mesmo estado e os dois passariam. A trava é a linha do bolão no banco, numa transação
/// que termina junto com a rota; quem chega depois espera e já lê o que o primeiro gravou.
/// Não use em rota que consulta serviço externo: o bolão ficaria parado esperando a resposta.
/// </summary>
public static class TravaDoBolao
{
    /// <summary>Marca as rotas com a trava, para um teste cobrar das novas.</summary>
    public sealed record Metadado;

    /// <summary>Para rotas com o Id do bolão em {id}.</summary>
    public static RouteHandlerBuilder UmaGravacaoPorVez(this RouteHandlerBuilder rota) =>
        rota.Travando(valores => Guid.TryParse(valores["id"]?.ToString(), out var id)
            ? $"SELECT 1 FROM boloes WHERE id = {id} FOR NO KEY UPDATE" : (FormattableString?)null);

    /// <summary>Para rotas com o Id do pedido de entrada em {id}.</summary>
    public static RouteHandlerBuilder UmaGravacaoPorVezNoBolaoDoPedido(this RouteHandlerBuilder rota) =>
        rota.Travando(valores => Guid.TryParse(valores["id"]?.ToString(), out var id)
            ? $"SELECT 1 FROM boloes WHERE grupo_id = (SELECT grupo_id FROM pedidos_de_entrada WHERE id = {id}) FOR NO KEY UPDATE" : (FormattableString?)null);

    /// <summary>Para rotas com o código do convite em {codigo}.</summary>
    public static RouteHandlerBuilder UmaGravacaoPorVezNoBolaoDoConvite(this RouteHandlerBuilder rota) =>
        rota.Travando(valores => valores["codigo"]?.ToString() is { } codigo ? DoConvite(codigo) : null);

    /// <summary>Trava o bolão do convite numa transação já aberta, quando o código vem no corpo da requisição.</summary>
    public static Task TravarBolaoDoConviteAsync(this BolaoDbContext db, string codigo, CancellationToken ct) =>
        db.Database.ExecuteSqlAsync(DoConvite(codigo), ct);

    private static FormattableString DoConvite(string codigo) =>
        $"SELECT 1 FROM boloes WHERE grupo_id = (SELECT grupo_id FROM convites WHERE codigo = {codigo}) FOR NO KEY UPDATE";

    /// <summary>
    /// Para limites que somam todos os bolões da pessoa. Exige uma transação aberta e vem sempre depois da trava do bolão:
    /// na ordem contrária, dois pedidos poderiam esperar um pelo outro para sempre.
    /// </summary>
    public static Task TravarPessoaAsync(this BolaoDbContext db, Guid usuarioId, CancellationToken ct) =>
        db.Database.ExecuteSqlAsync($"SELECT 1 FROM usuarios WHERE id = {usuarioId} FOR NO KEY UPDATE", ct);

    private static RouteHandlerBuilder Travando(this RouteHandlerBuilder rota, Func<RouteValueDictionary, FormattableString?> trava) => rota
        .WithMetadata(new Metadado())
        .AddEndpointFilter(async (contexto, proximo) =>
        {
            var ct = contexto.HttpContext.RequestAborted;
            var db = contexto.HttpContext.RequestServices.GetRequiredService<BolaoDbContext>();
            await using var transacao = await db.Database.BeginTransactionAsync(ct);
            if (trava(contexto.HttpContext.Request.RouteValues) is { } sql)
                await db.Database.ExecuteSqlAsync(sql, ct);
            // Exceção desfaz tudo; resposta de erro não gravou nada, então confirmar é indiferente.
            var resposta = await proximo(contexto);
            await transacao.CommitAsync(ct);
            return resposta;
        });
}
