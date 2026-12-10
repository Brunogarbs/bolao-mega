using System.Security.Cryptography;
using System.Text;
using Bolao.Infra.Identidade;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Bolao.Api.Autenticacao;

public sealed record TokenGerado(string Token, DateTimeOffset ExpiraEm);

public sealed class GeradorDeToken(IOptions<OpcoesJwt> opcoes)
{
    /// <summary>Claim que amarra o token à senha atual: trocar a senha muda o SecurityStamp e derruba os tokens anteriores.</summary>
    public const string Versao = "versao";

    /// <summary>O SecurityStamp gera os links de e-mail, então só vai no token um resumo dele.</summary>
    public static string VersaoDe(string? securityStamp) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(securityStamp ?? "")), 0, 16);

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
                [Versao] = VersaoDe(usuario.SecurityStamp),
                [JwtRegisteredClaimNames.Jti] = Guid.NewGuid().ToString(),
            },
            SigningCredentials = new SigningCredentials(jwt.ChaveDeAssinatura(), SecurityAlgorithms.HmacSha256),
        });

        return new TokenGerado(token, expiraEm);
    }
}
