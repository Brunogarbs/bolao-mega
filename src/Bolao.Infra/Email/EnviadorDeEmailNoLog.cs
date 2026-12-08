using Microsoft.Extensions.Logging;

namespace Bolao.Infra.Email;

/// <summary>
/// Somente para desenvolvimento: não envia nada, escreve a mensagem no log (inclusive os links com token).
/// Substituir por um provedor real (SMTP, SES, Resend...) antes de produção.
/// </summary>
internal sealed class EnviadorDeEmailNoLog(ILogger<EnviadorDeEmailNoLog> logger) : IEnviadorDeEmail
{
    public Task EnviarAsync(MensagemDeEmail mensagem, CancellationToken cancellationToken = default)
    {
        logger.LogWarning(
            "E-mail NÃO enviado (enviador de desenvolvimento). Para: {Para} | Assunto: {Assunto}\n{Corpo}",
            mensagem.Para, mensagem.Assunto, mensagem.Corpo);
        return Task.CompletedTask;
    }
}
