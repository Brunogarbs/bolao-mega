using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Bolao.Api.Autenticacao;

/// <summary>Seção "Jwt" da configuração. A chave nunca vai para o repositório fora do appsettings.Development.json.</summary>
public sealed class OpcoesJwt
{
    public const string Secao = "Jwt";
    public const int TamanhoMinimoDaChaveEmBytes = 32;

    public string Emissor { get; set; } = "bolao-mega";
    public string Audiencia { get; set; } = "bolao-mega";

    /// <summary>Segredo HMAC-SHA256, com pelo menos 32 bytes. Em produção: variável de ambiente Jwt__Chave.</summary>
    public string Chave { get; set; } = "";

    /// <summary>Validade do token. Longa porque ainda não há refresh token (o participante chega por link no WhatsApp).</summary>
    public int ExpiracaoEmMinutos { get; set; } = 60 * 24 * 7;

    public SymmetricSecurityKey ChaveDeAssinatura() => new(Encoding.UTF8.GetBytes(Chave));
}
