using System.Net.Http.Json;
using System.Text.Json;
using Bolao.Infra.Email;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Microsoft.Extensions.Options;

namespace Bolao.Infra.Tests.Email;

/// <summary>SMTP de verdade contra o Mailpit, a mesma caixa de entrada do docker-compose.</summary>
public sealed class TransporteSmtpTests : IAsyncLifetime
{
    private readonly IContainer _mailpit = new ContainerBuilder("axllent/mailpit:v1.34.1")
        .WithPortBinding(1025, assignRandomHostPort: true)
        .WithPortBinding(8025, assignRandomHostPort: true)
        .WithEnvironment("MP_SMTP_ALLOWED_RECIPIENTS", @"@exemplo\.com$")
        .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(r => r.ForPort(8025).ForPath("/readyz")))
        .Build();

    public Task InitializeAsync() => _mailpit.StartAsync();

    public Task DisposeAsync() => _mailpit.DisposeAsync().AsTask();

    private TransporteSmtp Transporte(SegurancaDoSmtp seguranca = SegurancaDoSmtp.Nenhuma) => new(Options.Create(new OpcoesDeEmail
    {
        Servidor = _mailpit.Hostname,
        Porta = _mailpit.GetMappedPublicPort(1025),
        Seguranca = seguranca,
        Remetente = "nao-responda@bolao.local",
    }));

    [Fact]
    public async Task Entrega_texto_e_html_com_acentos()
    {
        await Transporte().EntregarAsync(
            new MensagemDeEmail("ana@exemplo.com", "Confirmação do bolão", "Olá, João!", "<p>Olá, João!</p>"), CancellationToken.None);

        using var http = new HttpClient { BaseAddress = new Uri($"http://{_mailpit.Hostname}:{_mailpit.GetMappedPublicPort(8025)}") };
        var email = await http.GetFromJsonAsync<JsonElement>("/api/v1/message/latest");

        Assert.Equal("Confirmação do bolão", email.GetProperty("Subject").GetString());
        Assert.Equal("Bolão Mega", email.GetProperty("From").GetProperty("Name").GetString());
        Assert.Equal("ana@exemplo.com", email.GetProperty("To")[0].GetProperty("Address").GetString());
        Assert.Equal("Olá, João!", email.GetProperty("Text").GetString()!.Trim());
        Assert.Contains("<p>Olá, João!</p>", email.GetProperty("HTML").GetString());
    }

    [Theory]
    [InlineData("ana@recusado.com")]
    [InlineData("isto não é e-mail")]
    public async Task Destinatario_recusado_e_definitivo(string para) =>
        await Assert.ThrowsAsync<EmailRecusadoException>(() =>
            Transporte().EntregarAsync(new MensagemDeEmail(para, "Oi", "Oi"), CancellationToken.None));

    [Fact]
    public async Task Nao_envia_em_texto_puro_se_o_servidor_nao_oferece_tls() =>
        await Assert.ThrowsAsync<NotSupportedException>(() =>
            Transporte(SegurancaDoSmtp.StartTls).EntregarAsync(new MensagemDeEmail("ana@exemplo.com", "Oi", "Oi"), CancellationToken.None));
}
