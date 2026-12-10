using System.Security.Claims;
using Bolao.Api.Comum;
using Bolao.Infra.Identidade;
using Bolao.Infra.Persistencia;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Bolao.Api.Autenticacao;

public static class ContaEndpoints
{
    public sealed record ExcluirContaRequest(string? Senha);

    public static void MapConta(this IEndpointRouteBuilder app) =>
        app.MapPost("/me/delete", Excluir)
            .RequireRateLimiting(LimitesDeUso.PoliticaDaAutenticacao)
            .WithTags("Autenticação");

    /// <summary>
    /// Exclui a conta (LGPD). Os dados pessoais somem, mas jogos e pagamentos em bolões dos outros ficam como
    /// "Conta excluída", porque são a prova do que o grupo apostou. Bolões em que a pessoa está sozinha vão junto;
    /// os que ela criou e têm mais gente precisam ser excluídos antes, por decisão dela.
    /// </summary>
    private static async Task<IResult> Excluir(
        ExcluirContaRequest req, ClaimsPrincipal principal, UserManager<Usuario> usuarios, BolaoDbContext db,
        TimeProvider relogio, CancellationToken ct)
    {
        var validacao = new Validacao().Texto("senha", req.Senha, 128);
        if (!validacao.Valida)
            return validacao.Resultado();

        var usuario = await usuarios.FindByIdAsync(principal.UsuarioId().ToString());
        if (usuario is null)
            return Results.Unauthorized();
        if (await usuarios.IsLockedOutAsync(usuario))
            return Problemas.Erro(StatusCodes.Status423Locked, "conta_bloqueada", "Muitas tentativas. Tente de novo em alguns minutos.");
        if (!await usuarios.CheckPasswordAsync(usuario, req.Senha!))
        {
            await usuarios.AccessFailedAsync(usuario);
            return new Validacao().Erro("senha", "Senha incorreta.").Resultado();
        }

        // Ninguém entra nos bolões da pessoa entre a checagem e a exclusão. Em ordem, para duas travas não se cruzarem.
        await using var transacao = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlAsync($"SELECT 1 FROM boloes WHERE criado_por_id = {usuario.Id} ORDER BY id FOR NO KEY UPDATE", ct);
        var criados = await db.Boloes.Where(b => b.CriadoPorId == usuario.Id).ToListAsync(ct);
        var grupoIds = criados.Select(b => b.GrupoId).ToArray();
        var comMaisGente = await db.MembrosDoGrupo
            .Where(m => grupoIds.Contains(m.GrupoId) && m.UsuarioId != usuario.Id)
            .Select(m => m.GrupoId).Distinct().ToListAsync(ct);
        if (comMaisGente.Count > 0)
        {
            var nomes = criados.Where(b => comMaisGente.Contains(b.GrupoId)).Select(b => b.Nome).Order();
            return Problemas.Regra("conta_com_boloes",
                $"Outras pessoas participam de bolões que você criou. Exclua estes bolões antes: {string.Join(", ", nomes)}.");
        }

        db.Boloes.RemoveRange(criados);
        db.Grupos.RemoveRange(await db.Grupos.Where(g => grupoIds.Contains(g.Id)).ToListAsync(ct));
        db.PedidosDeEntrada.RemoveRange(await db.PedidosDeEntrada.Where(p => p.UsuarioId == usuario.Id).ToListAsync(ct));
        usuario.Anonimizar(relogio.GetUtcNow());
        // Grava tudo de uma vez: o Identity usa este mesmo contexto.
        var resultado = await usuarios.UpdateAsync(usuario);
        if (!resultado.Succeeded)
            throw new InvalidOperationException("Falha ao excluir a conta: " + string.Join(", ", resultado.Errors.Select(e => e.Code)));
        await transacao.CommitAsync(ct);

        return Results.NoContent();
    }
}
