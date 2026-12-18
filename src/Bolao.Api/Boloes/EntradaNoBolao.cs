using Bolao.Domain.Boloes;
using Bolao.Domain.Comum;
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
        var convite = await db.Convites.SingleOrDefaultAsync(c => c.Codigo == codigo, ct);
        var bolao = convite is null || !convite.Valido(agora)
            ? null
            : await db.Boloes.AsNoTracking().SingleOrDefaultAsync(b => b.GrupoId == convite.GrupoId, ct);
        if (bolao is null)
            return null;

        if (convite!.ParticipacaoId is { } participacaoId)
        {
            if (!await VincularAsync(db, bolao, participacaoId, usuarioId, agora, ct))
                return null;
            convite.Revogar(agora);
        }
        else
            await EntrarAsync(db, bolao, usuarioId, agora, ct);
        var pedido = await db.PedidosDeEntrada.SingleOrDefaultAsync(
            p => p.GrupoId == bolao.GrupoId && p.UsuarioId == usuarioId && p.Situacao == SituacaoDoPedido.Pendente, ct);
        pedido?.Cancelar(agora);
        return bolao;
    }

    /// <summary>
    /// Quem foi cadastrado sem conta entra pelo link pessoal e fica com a participação (jogos e pagamento), mesmo
    /// depois do prazo, porque ela já existia. Falso se a participação já foi de outra conta ou saiu do bolão.
    /// </summary>
    private static async Task<bool> VincularAsync(
        BolaoDbContext db, BolaoDoGrupo bolao, Guid participacaoId, Guid usuarioId, DateTimeOffset agora, CancellationToken ct)
    {
        var participacao = await db.Participacoes.SingleOrDefaultAsync(p => p.Id == participacaoId && p.BolaoId == bolao.Id, ct);
        if (participacao is not { SemConta: true })
            return false;
        if (await db.Participacoes.AnyAsync(p => p.BolaoId == bolao.Id && p.UsuarioId == usuarioId, ct))
            throw new RegraDeNegocioException(
                "Você já participa deste bolão com a sua conta. Peça a quem organiza para passar os jogos para você e remover o cadastro sem conta.");

        var grupo = await db.Grupos.Include(g => g.Membros).SingleAsync(g => g.Id == bolao.GrupoId, ct);
        grupo.AdicionarMembro(usuarioId, agora);
        participacao.VincularConta(usuarioId);
        return true;
    }
}
