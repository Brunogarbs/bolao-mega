namespace Bolao.Infra.Email;

/// <param name="Corpo">Texto puro: sempre vai, para quem não abre HTML.</param>
/// <param name="Html">Versão formatada, opcional.</param>
public sealed record MensagemDeEmail(string Para, string Assunto, string Corpo, string? Html = null);

public interface IEnviadorDeEmail
{
    /// <summary>Aceita a mensagem para envio. A entrega acontece depois, em segundo plano.</summary>
    Task EnviarAsync(MensagemDeEmail mensagem, CancellationToken cancellationToken = default);
}

/// <summary>Quem de fato entrega a mensagem (SMTP, o site ou log).</summary>
internal interface ITransporteDeEmail
{
    Task EntregarAsync(MensagemDeEmail mensagem, CancellationToken cancellationToken);
}

/// <summary>O servidor recusou a mensagem de vez (ex.: endereço inexistente). Tentar de novo não adianta.</summary>
internal sealed class EmailRecusadoException(string mensagem, Exception causa) : Exception(mensagem, causa);
