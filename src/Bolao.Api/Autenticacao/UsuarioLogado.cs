using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Bolao.Api.Autenticacao;

public static class UsuarioLogado
{
    /// <summary>Id do usuário do token (claim "sub"). Só use em rotas autenticadas.</summary>
    public static Guid UsuarioId(this ClaimsPrincipal usuario) =>
        Guid.Parse(usuario.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? throw new InvalidOperationException("Token sem claim 'sub'."));
}
