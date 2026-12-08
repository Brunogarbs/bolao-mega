namespace Bolao.Infra.Email;

public sealed record MensagemDeEmail(string Para, string Assunto, string Corpo);

public interface IEnviadorDeEmail
{
    Task EnviarAsync(MensagemDeEmail mensagem, CancellationToken cancellationToken = default);
}
