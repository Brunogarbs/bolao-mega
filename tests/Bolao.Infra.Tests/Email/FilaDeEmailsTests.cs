using Bolao.Infra.Email;
using Microsoft.Extensions.Logging.Abstractions;

namespace Bolao.Infra.Tests.Email;

public class FilaDeEmailsTests
{
    private static readonly MensagemDeEmail Mensagem = new("ana@exemplo.com", "Assunto", "Corpo");

    /// <summary>Falha nas primeiras <paramref name="falhas"/> tentativas.</summary>
    private sealed class TransporteFalso(int falhas, Func<Exception> erro) : ITransporteDeEmail
    {
        public int Tentativas;
        public List<MensagemDeEmail> Entregues { get; } = [];

        public Task EntregarAsync(MensagemDeEmail mensagem, CancellationToken cancellationToken)
        {
            if (++Tentativas <= falhas)
                throw erro();
            Entregues.Add(mensagem);
            return Task.CompletedTask;
        }
    }

    private static async Task EnviarEPararAsync(ITransporteDeEmail transporte, params MensagemDeEmail[] mensagens)
    {
        using var fila = new FilaDeEmails(transporte, NullLogger<FilaDeEmails>.Instance) { Esperas = [TimeSpan.Zero, TimeSpan.Zero] };
        foreach (var m in mensagens)
            await fila.EnviarAsync(m);
        await fila.StartAsync(CancellationToken.None);
        // Com espera zero as tentativas acabam logo; parar em seguida também garante que a fila foi esvaziada.
        await Task.Delay(200);
        await fila.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task Tenta_de_novo_quando_o_servidor_falha()
    {
        var transporte = new TransporteFalso(falhas: 2, () => new IOException("fora do ar"));

        await EnviarEPararAsync(transporte, Mensagem);

        Assert.Equal([Mensagem], transporte.Entregues);
        Assert.Equal(3, transporte.Tentativas);
    }

    [Fact]
    public async Task Desiste_de_uma_mensagem_sem_travar_as_proximas()
    {
        var transporte = new TransporteFalso(falhas: 3, () => new IOException("fora do ar"));
        var proxima = Mensagem with { Para = "beto@exemplo.com" };

        await EnviarEPararAsync(transporte, Mensagem, proxima);

        Assert.Equal([proxima], transporte.Entregues);
    }

    [Fact]
    public async Task Recusa_definitiva_nao_e_repetida()
    {
        var transporte = new TransporteFalso(falhas: 1, () => new EmailRecusadoException("não existe", new IOException()));

        await EnviarEPararAsync(transporte, Mensagem);

        Assert.Equal(1, transporte.Tentativas);
        Assert.Empty(transporte.Entregues);
    }

    [Fact]
    public async Task Parar_entrega_o_que_ja_estava_na_fila_sem_esperar()
    {
        var transporte = new TransporteFalso(falhas: 1, () => new IOException("fora do ar"));
        using var fila = new FilaDeEmails(transporte, NullLogger<FilaDeEmails>.Instance) { Esperas = [TimeSpan.FromHours(1)] };
        await fila.StartAsync(CancellationToken.None);
        await fila.EnviarAsync(Mensagem);
        while (Volatile.Read(ref transporte.Tentativas) == 0)
            await Task.Delay(10);

        await fila.StopAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal([Mensagem], transporte.Entregues);
    }
}
