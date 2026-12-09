using System.Net;
using System.Text.Json;
using Bolao.Infra.Email;
using Bolao.Infra.Site;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Bolao.Infra.Tests.Email;

public class TransportePeloSiteTests
{
    private const string Segredo = "segredo-de-teste-com-mais-de-32-caracteres";
    private static readonly MensagemDeEmail Mensagem = new("ana@exemplo.com", "Confirme", "texto", "<p>html</p>");

    private static (TransportePeloSite Transporte, SiteFalso Site) Criar(HttpStatusCode resposta)
    {
        var site = new SiteFalso(resposta);
        return (new TransportePeloSite(new HttpClient(site) { BaseAddress = new Uri("https://site.teste/") }), site);
    }

    [Fact]
    public async Task Pede_o_envio_ao_site()
    {
        var (transporte, site) = Criar(HttpStatusCode.NoContent);

        await transporte.EntregarAsync(Mensagem, default);

        Assert.Equal("https://site.teste/api/interno/email", site.Url);
        var corpo = JsonDocument.Parse(site.Corpo!).RootElement;
        Assert.Equal("ana@exemplo.com", corpo.GetProperty("para").GetString());
        Assert.Equal("<p>html</p>", corpo.GetProperty("html").GetString());
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.UnprocessableEntity)]
    [InlineData(HttpStatusCode.TemporaryRedirect)]
    public async Task Configuracao_errada_nao_adianta_tentar_de_novo(HttpStatusCode status) =>
        await Assert.ThrowsAsync<EmailRecusadoException>(() => Criar(status).Transporte.EntregarAsync(Mensagem, default));

    [Theory]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    public async Task Falha_passageira_permite_nova_tentativa(HttpStatusCode status) =>
        await Assert.ThrowsAsync<HttpRequestException>(() => Criar(status).Transporte.EntregarAsync(Mensagem, default));

    [Theory]
    [InlineData("curto", "https://site.teste", "SegredoDoFront")]
    [InlineData(Segredo, "http://site.teste", "UrlDoFront")]
    public void Sem_segredo_forte_ou_https_a_api_nao_sobe(string segredo, string url, string trecho)
    {
        var configuracao = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Bolao"] = "Host=x",
            ["Email:PeloSite"] = "true",
            ["App:SegredoDoFront"] = segredo,
            ["App:UrlDoFront"] = url,
        }).Build();

        Assert.Contains(trecho, Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddInfra(configuracao)).Message);
    }

    [Fact]
    public void Conexao_com_o_site_leva_o_segredo()
    {
        using var http = ConexaoComOSite.Criar(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["App:SegredoDoFront"] = Segredo,
            ["App:UrlDoFront"] = "https://site.teste",
        }).Build(), "Email:PeloSite");

        Assert.Equal(Segredo, http.DefaultRequestHeaders.GetValues("X-Segredo-Do-Front").Single());
        Assert.Equal("https://site.teste/", http.BaseAddress!.ToString());
    }

    private sealed class SiteFalso(HttpStatusCode resposta) : HttpMessageHandler
    {
        public string? Url { get; private set; }
        public string? Corpo { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage pedido, CancellationToken ct)
        {
            Url = pedido.RequestUri!.ToString();
            Corpo = await pedido.Content!.ReadAsStringAsync(ct);
            return new HttpResponseMessage(resposta);
        }
    }
}
