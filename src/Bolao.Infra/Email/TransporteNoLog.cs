using Microsoft.Extensions.Logging;

namespace Bolao.Infra.Email;

/// <summary>Email:SomenteLog = true. Escreve a mensagem no log, inclusive os links com token.</summary>
internal sealed class TransporteNoLog(ILogger<TransporteNoLog> logger) : ITransporteDeEmail
{
    public Task EntregarAsync(MensagemDeEmail mensagem, CancellationToken cancellationToken)
    {
        logger.LogWarning(
            "E-mail NÃO enviado (Email:SomenteLog). Para: {Para} | Assunto: {Assunto}\n{Corpo}",
            mensagem.Para, mensagem.Assunto, mensagem.Corpo);
        return Task.CompletedTask;
    }
}
