using Bolao.Infra.Identidade;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Bolao.Api.Autenticacao;

public sealed record TokenGerado(string Token, DateTimeOffset ExpiraEm);

public sealed class GeradorDeToken(IOptions<OpcoesJwt> opcoes)
{
    private readonly JsonWebTokenHandler _handler = new();

    public TokenGerado Gerar(Usuario usuario)
    {
        var jwt = opcoes.Value;

        // Relógio do sistema de propósito: a validação do JwtBearer também usa o relógio do sistema.
        var agora = DateTimeOffset.UtcNow;
        var expiraEm = agora.AddMinutes(jwt.ExpiracaoEmMinutos);

        var token = _handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = jwt.Emissor,
            Audience = jwt.Audiencia,
            IssuedAt = agora.UtcDateTime,
            NotBefore = agora.UtcDateTime,
            Expires = expiraEm.UtcDateTime,
            Claims = new Dictionary<string, object>
            {
                [JwtRegisteredClaimNames.Sub] = usuario.Id.ToString(),
                [JwtRegisteredClaimNames.UniqueName] = usuario.UserName!,
                [JwtRegisteredClaimNames.Email] = usuario.Email!,
                [JwtRegisteredClaimNames.Name] = usuario.Nome,
                [JwtRegisteredClaimNames.Jti] = Guid.NewGuid().ToString(),
            },
            SigningCredentials = new SigningCredentials(jwt.ChaveDeAssinatura(), SecurityAlgorithms.HmacSha256),
        });

        return new TokenGerado(token, expiraEm);
    }
}
