using System.Net;
using System.Net.Http.Json;

namespace Bolao.Infra.Email;

/// <summary>
/// Email:PeloSite = true. Hospedagens gratuitas bloqueiam SMTP: a Api pede ao site (que roda em outro lugar, por
/// HTTPS) que envie. O site só obedece com o segredo combinado, App:SegredoDoFront.
/// </summary>
internal sealed class TransportePeloSite(HttpClient http, string segredo) : ITransporteDeEmail
{
    public const string Caminho = "api/interno/email";
    public const int TamanhoMinimoDoSegredo = 32;

    /// <summary>Não segue redirecionamento: levaria o segredo e o link com token para outro endereço.</summary>
    public static HttpClient CriarCliente(Uri urlDoSite) =>
        new(new SocketsHttpHandler { AllowAutoRedirect = false, PooledConnectionLifetime = TimeSpan.FromMinutes(5) })
        {
            BaseAddress = new Uri(urlDoSite.AbsoluteUri.TrimEnd('/') + "/"),
            Timeout = TimeSpan.FromSeconds(60),
        };

    public async Task EntregarAsync(MensagemDeEmail mensagem, CancellationToken cancellationToken)
    {
        using var pedido = new HttpRequestMessage(HttpMethod.Post, Caminho)
        {
            Content = JsonContent.Create(new { para = mensagem.Para, assunto = mensagem.Assunto, corpo = mensagem.Corpo, html = mensagem.Html }),
        };
        pedido.Headers.Add("X-Segredo-Do-Front", segredo);

        using var resposta = await http.SendAsync(pedido, cancellationToken);
        if (resposta.IsSuccessStatusCode)
            return;

        var erro = new HttpRequestException($"O site respondeu {(int)resposta.StatusCode} ao pedido de envio.", null, resposta.StatusCode);
        // Só falha passageira merece nova tentativa; o resto é segredo, endereço ou senha errados.
        if ((int)resposta.StatusCode >= 500 || resposta.StatusCode is HttpStatusCode.TooManyRequests or HttpStatusCode.RequestTimeout)
            throw erro;
        throw new EmailRecusadoException(
            "O site não enviou o e-mail. Confira App:UrlDoFront, o segredo (SEGREDO_DO_FRONT) e o log do site.", erro);
    }
}
