using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Bolao.Infra.Email;

internal sealed class TransporteSmtp(IOptions<OpcoesDeEmail> opcoes) : ITransporteDeEmail
{
    private const int TempoLimiteEmMilissegundos = 15_000;

    public async Task EntregarAsync(MensagemDeEmail mensagem, CancellationToken cancellationToken)
    {
        var o = opcoes.Value;
        using var email = Montar(mensagem, o);
        using var smtp = new SmtpClient { Timeout = TempoLimiteEmMilissegundos };

        await smtp.ConnectAsync(o.Servidor, o.Porta, o.Seguranca switch
        {
            SegurancaDoSmtp.Ssl => SecureSocketOptions.SslOnConnect,
            SegurancaDoSmtp.Nenhuma => SecureSocketOptions.None,
            // Exige o TLS: StartTlsWhenAvailable seguiria em texto puro se alguém no caminho o escondesse.
            _ => SecureSocketOptions.StartTls,
        }, cancellationToken);
        if (o.Usuario.Length > 0)
        {
            try
            {
                await smtp.AuthenticateAsync(o.Usuario, o.Senha, cancellationToken);
            }
            // Insistir com a senha errada só faria o provedor bloquear a conta.
            catch (AuthenticationException ex)
            {
                throw new EmailRecusadoException("O servidor de e-mail recusou Email:Usuario e Email:Senha.", ex);
            }
        }

        try
        {
            await smtp.SendAsync(new SmtpSendRequest(email), cancellationToken);
        }
        catch (SmtpCommandException ex) when ((int)ex.StatusCode >= 500)
        {
            throw new EmailRecusadoException("O servidor de e-mail recusou a mensagem.", ex);
        }

        // Já entregue: falha ao se despedir não pode fazer a mensagem ir de novo.
        try
        {
            await smtp.DisconnectAsync(quit: true, cancellationToken);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
        }
    }

    private static MimeMessage Montar(MensagemDeEmail mensagem, OpcoesDeEmail o)
    {
        if (!MailboxAddress.TryParse(mensagem.Para, out var para))
            throw new EmailRecusadoException("Endereço de e-mail inválido.", new FormatException());

        var email = new MimeMessage { Subject = mensagem.Assunto };
        email.From.Add(new MailboxAddress(o.NomeDoRemetente, MailboxAddress.Parse(o.Remetente).Address));
        email.To.Add(para);
        email.Body = new BodyBuilder { TextBody = mensagem.Corpo, HtmlBody = mensagem.Html }.ToMessageBody();
        return email;
    }
}
