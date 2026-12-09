using System.Threading.Channels;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Bolao.Infra.Email;

/// <summary>
/// Guarda os e-mails em memória e entrega em segundo plano, com novas tentativas. Assim o cadastro não falha nem
/// demora por causa do servidor de e-mail, e o tempo de resposta de "esqueci a senha" não revela se a conta existe.
/// O que estiver na fila se perde se o processo cair: a pessoa pede um novo link.
/// </summary>
internal sealed class FilaDeEmails(ITransporteDeEmail transporte, ILogger<FilaDeEmails> logger) : BackgroundService, IEnviadorDeEmail
{
    private const int Capacidade = 1_000;

    private readonly Channel<MensagemDeEmail> _fila = Channel.CreateBounded<MensagemDeEmail>(Capacidade);
    private readonly CancellationTokenSource _parando = new();

    /// <summary>Espera antes de cada nova tentativa.</summary>
    internal TimeSpan[] Esperas { get; init; } = [TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(30)];

    public Task EnviarAsync(MensagemDeEmail mensagem, CancellationToken cancellationToken = default)
    {
        if (!_fila.Writer.TryWrite(mensagem))
            logger.LogError("Fila de e-mails cheia ou encerrando: \"{Assunto}\" descartado.", mensagem.Assunto);
        return Task.CompletedTask;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Sem o token aqui: ao parar, o StopAsync fecha a fila e deixa terminar o que já entrou.
        await foreach (var mensagem in _fila.Reader.ReadAllAsync(CancellationToken.None))
            await EntregarAsync(mensagem, stoppingToken);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _fila.Writer.TryComplete();
        await _parando.CancelAsync();
        if (ExecuteTask is { } execucao)
            await Task.WhenAny(execucao, Task.Delay(Timeout.Infinite, cancellationToken));
        await base.StopAsync(cancellationToken);
    }

    private async Task EntregarAsync(MensagemDeEmail mensagem, CancellationToken ct)
    {
        for (var tentativa = 1; ; tentativa++)
        {
            try
            {
                await transporte.EntregarAsync(mensagem, ct);
                logger.LogInformation("E-mail \"{Assunto}\" entregue ao servidor.", mensagem.Assunto);
                return;
            }
            // Nunca loga o corpo: ele tem o link com o token.
            catch (Exception ex) when (ex is EmailRecusadoException || tentativa > Esperas.Length || _parando.IsCancellationRequested)
            {
                logger.LogError(ex, "E-mail \"{Assunto}\" não foi enviado (tentativa {Tentativa}).", mensagem.Assunto, tentativa);
                return;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Falha ao enviar o e-mail \"{Assunto}\" (tentativa {Tentativa}); vou tentar de novo.", mensagem.Assunto, tentativa);
            }

            // Se a Api estiver parando, pula a espera e faz a última tentativa já.
            await Task.Delay(Esperas[tentativa - 1], _parando.Token).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    public override void Dispose()
    {
        _parando.Dispose();
        base.Dispose();
    }
}
