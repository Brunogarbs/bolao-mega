using Bolao.Domain.Boloes;
using Bolao.Domain.Grupos;
using Bolao.Infra.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Bolao.Api.Comum;

public sealed record BolaoComPapel(BolaoDoGrupo Bolao, Papel Papel)
{
    public bool PodeOrganizar => Papel is Papel.Dono or Papel.Admin;
}

/// <summary>
/// Verificações de acesso. Quem não é membro do bolão recebe 404 (não 403), para não revelar
/// que o bolão existe.
/// </summary>
public sealed class Acesso(BolaoDbContext db)
{
    public Task<Papel?> PapelNoGrupoAsync(Guid grupoId, Guid usuarioId, CancellationToken ct) =>
        db.MembrosDoGrupo
            .Where(m => m.GrupoId == grupoId && m.UsuarioId == usuarioId)
            .Select(m => (Papel?)m.Papel)
            .SingleOrDefaultAsync(ct);

    /// <param name="rastrear">true quando o bolão vai ser alterado e salvo.</param>
    public async Task<BolaoComPapel?> BolaoAsync(Guid bolaoId, Guid usuarioId, CancellationToken ct, bool rastrear = false)
    {
        var consulta = rastrear ? db.Boloes : db.Boloes.AsNoTracking();
        var bolao = await consulta.SingleOrDefaultAsync(b => b.Id == bolaoId, ct);
        if (bolao is null)
            return null;

        var papel = await PapelNoGrupoAsync(bolao.GrupoId, usuarioId, ct);
        return papel is null ? null : new BolaoComPapel(bolao, papel.Value);
    }

    /// <summary>O bolão para quem organiza (dono ou admin) ou, no lugar dele, a resposta de recusa.</summary>
    /// <param name="rastrear">true quando o bolão vai ser alterado e salvo.</param>
    public async Task<(BolaoComPapel? Bolao, IResult? Recusa)> ParaOrganizarAsync(
        Guid bolaoId, Guid usuarioId, CancellationToken ct, bool rastrear = false)
    {
        var bolao = await BolaoAsync(bolaoId, usuarioId, ct, rastrear);
        if (bolao is null)
            return (null, BolaoNaoEncontrado());
        return bolao.PodeOrganizar ? (bolao, null) : (null, SomenteOrganizador());
    }

    public static IResult BolaoNaoEncontrado() => Problemas.NaoEncontrado("Bolão não encontrado.");

    public static IResult SomenteOrganizador() => Problemas.SemPermissao("Somente o dono ou um admin do bolão pode fazer isso.");
}
