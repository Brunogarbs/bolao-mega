using Microsoft.Extensions.Configuration;

namespace Bolao.Infra.Site;

/// <summary>
/// Chamadas da Api ao próprio site, que roda em outra hospedagem e faz o que a da Api não consegue (SMTP, falar com
/// a Caixa). O site só obedece com o segredo combinado, App:SegredoDoFront.
/// </summary>
internal static class ConexaoComOSite
{
    public const string CabecalhoDoSegredo = "X-Segredo-Do-Front";
    private const int TamanhoMinimoDoSegredo = 32;

    /// <param name="opcao">Configuração que pediu a conexão, para a mensagem de erro.</param>
    public static HttpClient Criar(IConfiguration configuration, string opcao)
    {
        var segredo = configuration["App:SegredoDoFront"] ?? "";
        if (segredo.Length < TamanhoMinimoDoSegredo)
            throw new InvalidOperationException($"{opcao} exige App:SegredoDoFront com pelo menos {TamanhoMinimoDoSegredo} caracteres.");
        if (!Uri.TryCreate(configuration["App:UrlDoFront"], UriKind.Absolute, out var site) || (site.Scheme != Uri.UriSchemeHttps && !site.IsLoopback))
            throw new InvalidOperationException($"{opcao} exige App:UrlDoFront com https.");

        // Não segue redirecionamento: levaria o segredo (e, nos e-mails, o link com token) para outro endereço.
        var http = new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false, PooledConnectionLifetime = TimeSpan.FromMinutes(5) })
        {
            BaseAddress = new Uri(site.AbsoluteUri.TrimEnd('/') + "/"),
            Timeout = TimeSpan.FromSeconds(60),
        };
        http.DefaultRequestHeaders.Add(CabecalhoDoSegredo, segredo);
        return http;
    }
}
