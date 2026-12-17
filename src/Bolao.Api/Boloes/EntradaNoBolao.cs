using Bolao.Domain.Boloes;
using Bolao.Api.Comum;
using Bolao.Domain.Grupos;
using Bolao.Domain.Participacoes;
using Bolao.Infra.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Bolao.Api.Boloes;

/// <summary>O que acontece quando alguém entra, por convite ou por pedido aprovado. Não salva.</summary>
internal static class EntradaNoBolao
{
    /// <summary>
    /// Entra já como participante; depois do prazo de pagamento só acompanha (vê tudo, mas não joga). Idempotente.
    /// </summary>
    /// <returns>Se a pessoa está participando.</returns>
    public static async Task<bool> EntrarAsync(BolaoDbContext db, BolaoDoGrupo bolao, Guid usuarioId, DateTimeOffset agora, CancellationToken ct)
    {
        var grupo = await db.Grupos.Include(g => g.Membros).SingleAsync(g => g.Id == bolao.GrupoId, ct);
        grupo.AdicionarMembro(usuarioId, agora);

        if (await db.Participacoes.AnyAsync(p => p.BolaoId == bolao.Id && p.UsuarioId == usuarioId, ct))
            return true;
        if (agora >= bolao.PrazoParaPagamento)
            return false;
        db.Participacoes.Add(new Participacao(bolao.Id, usuarioId, agora));
        return true;
    }

    /// <summary>
    /// Entra pelo código do convite e cancela o pedido de entrada que a pessoa tivesse feito. Nulo se o convite não vale.
    /// Precisa da trava do bolão do convite (<see cref="TravaDoBolao"/>). Não salva.
    /// </summary>
    public static async Task<BolaoDoGrupo?> PorConviteAsync(BolaoDbContext db, string codigo, Guid usuarioId, DateTimeOffset agora, CancellationToken ct)
    {
        var convite = await db.Convites.AsNoTracking().SingleOrDefaultAsync(c => c.Codigo == codigo, ct);
        var bolao = convite is null || !convite.Valido(agora)
            ? null
            : await db.Boloes.AsNoTracking().SingleOrDefaultAsync(b => b.GrupoId == convite.GrupoId, ct);
        if (bolao is null)
            return null;

        await EntrarAsync(db, bolao, usuarioId, agora, ct);
        var pedido = await db.PedidosDeEntrada.SingleOrDefaultAsync(
            p => p.GrupoId == bolao.GrupoId && p.UsuarioId == usuarioId && p.Situacao == SituacaoDoPedido.Pendente, ct);
        pedido?.Cancelar(agora);
        return bolao;
    }
}
