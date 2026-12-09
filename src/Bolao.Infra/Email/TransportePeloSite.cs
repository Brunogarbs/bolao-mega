using System.Net;
using System.Net.Http.Json;

namespace Bolao.Infra.Email;

/// <summary>
/// Email:PeloSite = true. Hospedagens gratuitas bloqueiam SMTP: a Api pede ao site (que roda em outro lugar, por
/// HTTPS) que envie.
/// </summary>
internal sealed class TransportePeloSite(HttpClient http) : ITransporteDeEmail
{
    public const string Caminho = "api/interno/email";

    public async Task EntregarAsync(MensagemDeEmail mensagem, CancellationToken cancellationToken)
    {
        using var pedido = new HttpRequestMessage(HttpMethod.Post, Caminho)
        {
            Content = JsonContent.Create(new { para = mensagem.Para, assunto = mensagem.Assunto, corpo = mensagem.Corpo, html = mensagem.Html }),
        };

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
