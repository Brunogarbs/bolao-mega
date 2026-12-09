using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace Bolao.Api.Comum;

/// <summary>
/// De quem é a requisição, para o limite por IP. Os usuários chegam pelo servidor do front, então o IP da conexão
/// seria o mesmo para todos: o front informa o IP verdadeiro e prova que é ele com um segredo. Sem o segredo certo
/// o cabeçalho é ignorado, senão qualquer um escaparia do limite inventando IPs.
/// </summary>
public static class IpDoCliente
{
    public const string CabecalhoDoIp = "X-Cliente-Ip";
    public const string CabecalhoDoSegredo = "X-Segredo-Do-Front";

    public static string Obter(HttpContext contexto)
    {
        var segredo = contexto.RequestServices.GetRequiredService<IOptions<OpcoesDoApp>>().Value.SegredoDoFront;
        var ip = VeioDoFront(contexto.Request, segredo) && IPAddress.TryParse(contexto.Request.Headers[CabecalhoDoIp], out var informado)
            ? informado
            : contexto.Connection.RemoteIpAddress;
        return ip is null ? "desconhecido" : Agrupar(ip);
    }

    private static bool VeioDoFront(HttpRequest requisicao, string segredo) =>
        segredo.Length > 0 && CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(segredo), Encoding.UTF8.GetBytes(requisicao.Headers[CabecalhoDoSegredo].ToString()));

    /// <summary>Uma casa com IPv6 tem um /64 inteiro de endereços: conta como um só.</summary>
    private static string Agrupar(IPAddress ip)
    {
        if (ip.IsIPv4MappedToIPv6)
            ip = ip.MapToIPv4();
        return ip.AddressFamily == AddressFamily.InterNetworkV6
            ? Convert.ToHexString(ip.GetAddressBytes().AsSpan(0, 8))
            : ip.ToString();
    }
}
