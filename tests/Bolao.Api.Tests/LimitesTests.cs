using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Bolao.Domain.Boloes;
using Bolao.Infra.Persistencia;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Bolao.Api.Tests;

[Collection(ColecaoApi.Nome)]
public class LimitesTests(ApiFixture api)
{
    [Fact]
    public async Task Cada_pessoa_tem_o_proprio_limite_em_todas_as_rotas()
    {
        await using var fabrica = api.Fabrica.WithWebHostBuilder(host => host.UseSetting("LimiteDeRequisicoes:GeralPorMinuto", "3"));
        using var ana = Entrar(fabrica.CreateClient(), await Usuarios.CriarAsync(api));
        using var beto = Entrar(fabrica.CreateClient(), await Usuarios.CriarAsync(api));
        using var semLogin = fabrica.CreateClient();

        foreach (var rota in new[] { "/me", "/pools", "/me/games" })
            await (await ana.GetAsync(rota)).Json(HttpStatusCode.OK);
        var barrada = await ana.GetAsync("/me");
        Assert.Equal("muitas_requisicoes", await barrada.Codigo(HttpStatusCode.TooManyRequests));
        Assert.True(barrada.Headers.RetryAfter!.Delta > TimeSpan.Zero);

        // Mesmo IP, outra pessoa: não paga pelo excesso da primeira.
        await (await beto.GetAsync("/me")).Json(HttpStatusCode.OK);

        // Sem login conta por IP, inclusive em rota que seria recusada.
        for (var i = 0; i < 3; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await semLogin.GetAsync("/pools")).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await semLogin.GetAsync("/pools")).StatusCode);
        // A hospedagem pergunta a toda hora se a Api está de pé: nunca pode ser barrada.
        Assert.Equal(HttpStatusCode.OK, (await semLogin.GetAsync("/health/live")).StatusCode);
    }

    [Fact]
    public async Task Premio_de_um_bilhao_e_dividido_em_centavos_exatos()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        var dono = turma.Dono.Http;
        var participacao = (await (await dono.PostAsync($"/pools/{bolaoId}/shares", null)).Json(HttpStatusCode.Created)).GetProperty("id").GetGuid();
        await (await dono.PatchAsJsonAsync($"/pools/{bolaoId}/shares/{participacao}", new { pago = true })).Json(HttpStatusCode.OK);

        await (await dono.PutAsJsonAsync($"/pools/{bolaoId}/prize", new { valor = 1_000_000_000.01m })).Json(HttpStatusCode.NoContent);

        var rateio = await (await dono.GetAsync($"/pools/{bolaoId}/split")).Json(HttpStatusCode.OK);
        Assert.Equal(1_000_000_000.01m, rateio.GetProperty("valorPorPessoa").GetDecimal());
    }

    [Fact]
    public async Task Maiores_valores_aceitos_cabem_no_banco_e_acima_deles_e_422()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma, dezenasPorJogo: 20, valorPorPessoa: 9_999_999_999.99m);
        Task<HttpResponseMessage> Premio(decimal valor) => turma.Dono.Http.PutAsJsonAsync($"/pools/{bolaoId}/prize", new { valor });

        await (await Premio(9_999_999_999.99m)).Json(HttpStatusCode.NoContent);
        await (await turma.Dono.Http.GetAsync($"/pools/{bolaoId}")).Json(HttpStatusCode.OK);
        Assert.Equal("regra_de_negocio", await (await Premio(10_000_000_000m)).Codigo(HttpStatusCode.UnprocessableEntity));
        Assert.Equal("regra_de_negocio", await (await Premio(decimal.MaxValue)).Codigo(HttpStatusCode.UnprocessableEntity));
    }

    [Theory]
    [InlineData("/health/live")]
    [InlineData("/pools")]
    [InlineData("/nao-existe")]
    [InlineData("/draws/MegaSena/1")]
    public async Task Toda_resposta_leva_os_cabecalhos_de_seguranca(string rota)
    {
        var resposta = await api.NovoCliente().GetAsync(rota);

        Assert.Equal("nosniff", Assert.Single(resposta.Headers.GetValues("X-Content-Type-Options")));
        Assert.StartsWith("max-age=", Assert.Single(resposta.Headers.GetValues("Strict-Transport-Security")));
    }

    [Fact]
    public async Task Bolao_cheio_recusa_jogo_avulso_lote_e_importacao()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var origem = await Cenarios.BolaoAsync(api, turma);
        var jogoDaOrigem = (await Cenarios.JogarAsync(turma.Membro, origem, 50, 51, 52, 53, 54, 55)).Id();
        var cheio = await Cenarios.BolaoAsync(api, turma);
        var participacao = await Cenarios.EntrarAsync(turma.Membro, cheio);
        Task<HttpResponseMessage> Lote(params int[][] jogos) => turma.Membro.Http.PostAsJsonAsync($"/pools/{cheio}/games/batch",
            new { jogos = jogos.Select((dezenas, i) => new { linha = i + 1, participacaoId = participacao, dezenas }) });

        // 1.999 jogos de uma vez também prova que o maior lote cabe nos limites.
        await (await Lote(Combinacoes().Take(BolaoDoGrupo.MaximoDeJogos - 1).ToArray())).Json(HttpStatusCode.OK);
        Assert.Equal("regra_de_negocio", await (await Lote([1, 2, 3, 4, 5, 60], [1, 2, 3, 4, 6, 60])).Codigo(HttpStatusCode.UnprocessableEntity));
        Assert.Equal(BolaoDoGrupo.MaximoDeJogos - 1, await JogosAsync(cheio));

        await Cenarios.JogarAsync(turma.Membro, cheio, 1, 2, 3, 4, 5, 60);
        Assert.Equal("regra_de_negocio", await (await turma.Membro.Http.PostAsJsonAsync($"/pools/{cheio}/games",
            new { dezenas = new[] { 1, 2, 3, 4, 6, 60 } })).Codigo(HttpStatusCode.UnprocessableEntity));
        Assert.Equal("regra_de_negocio", await (await turma.Membro.Http.PostAsJsonAsync($"/pools/{cheio}/games/import",
            new { jogoIds = new[] { jogoDaOrigem } })).Codigo(HttpStatusCode.UnprocessableEntity));
        Assert.Equal(BolaoDoGrupo.MaximoDeJogos, await JogosAsync(cheio));
    }

    [Fact]
    public async Task Pedidos_simultaneos_nao_passam_do_teto_de_boloes_por_pessoa()
    {
        var pessoa = await Usuarios.CriarAsync(api);
        var agora = api.Relogio.GetUtcNow();
        Task<HttpResponseMessage> Criar() => pessoa.Http.PostAsJsonAsync("/pools", new
        {
            nome = "Muitos", loteria = "MegaSena", concurso = 4_000, dezenasPorJogo = 6, valorPorPessoa = 10m,
            prazoParaJogos = agora.AddDays(10), prazoParaPagamento = agora.AddDays(9),
        });
        for (var i = 0; i < BolaoDoGrupo.MaximoPorCriador - 2; i++)
            await (await Criar()).Json(HttpStatusCode.Created);

        var respostas = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Criar()));

        Assert.Equal(2, respostas.Count(r => r.StatusCode == HttpStatusCode.Created));
        foreach (var recusada in respostas.Where(r => r.StatusCode != HttpStatusCode.Created))
            Assert.Equal("regra_de_negocio", await recusada.Codigo(HttpStatusCode.UnprocessableEntity));
    }

    /// <summary>O limite do corpo é do Kestrel, que o servidor de testes em memória não tem: aqui a Api sobe de verdade.</summary>
    [Fact]
    public async Task Envio_grande_demais_e_recusado_e_so_os_arquivos_podem_passar_de_1_MB()
    {
        await using var fabrica = new FabricaComKestrel(api);
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        using var http = Entrar(new HttpClient { BaseAddress = fabrica.Endereco() }, turma.Dono);
        // Pergunta antes de mandar o corpo; sem isso o servidor corta a conexão no meio e a resposta pode se perder.
        http.DefaultRequestHeaders.ExpectContinue = true;

        Task<HttpResponseMessage> Json(int bytes) => http.PostAsync($"/pools/{bolaoId}/games",
            new StringContent("{\"dezenas\":null,\"x\":\"" + new string('a', bytes) + "\"}", Encoding.UTF8, "application/json"));
        Task<HttpResponseMessage> Arquivo(string rota, int bytes)
        {
            var conteudo = new byte[bytes];
            "%PDF-1.7"u8.CopyTo(conteudo);
            return http.PostAsync($"/pools/{bolaoId}/{rota}", new MultipartFormDataContent { { new ByteArrayContent(conteudo), "arquivo", "arquivo.pdf" } });
        }
        const int mega = 1024 * 1024;

        Assert.Equal("participacao_necessaria", await (await Json(mega / 2)).Codigo(HttpStatusCode.UnprocessableEntity));
        Assert.Equal("envio_muito_grande", await (await Json(mega + 1)).Codigo(HttpStatusCode.RequestEntityTooLarge));

        await (await Arquivo("tickets", 4 * mega)).Json(HttpStatusCode.Created);
        Assert.Equal("envio_muito_grande", await (await Arquivo("tickets", 5 * mega + 1)).Codigo(HttpStatusCode.RequestEntityTooLarge));

        // Pouco acima de 2 MB, a planilha ainda recebe a explicação da própria rota.
        var planilha = await (await Arquivo("games/spreadsheet", 2 * mega + 1)).Content.ReadAsStringAsync();
        Assert.Contains("2 MB", planilha);
        Assert.Equal("envio_muito_grande", await (await Arquivo("games/spreadsheet", 3 * mega + 1)).Codigo(HttpStatusCode.RequestEntityTooLarge));
    }

    private static HttpClient Entrar(HttpClient http, UsuarioDeTeste usuario)
    {
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", usuario.Http.DefaultRequestHeaders.Authorization!.Parameter);
        return http;
    }

    private async Task<int> JogosAsync(Guid bolaoId)
    {
        using var escopo = api.Fabrica.Services.CreateScope();
        return await escopo.ServiceProvider.GetRequiredService<BolaoDbContext>().Jogos.CountAsync(j => j.BolaoId == bolaoId);
    }

    /// <summary>Jogos diferentes, todos sem a dezena 60.</summary>
    private static IEnumerable<int[]> Combinacoes() =>
        from a in Enumerable.Range(4, 20)
        from b in Enumerable.Range(a + 1, 10)
        from c in Enumerable.Range(b + 1, 15)
        select new[] { 1, 2, 3, a, b, c };
}

/// <summary>A mesma Api dos outros testes, escutando numa porta de verdade (além do servidor em memória que a fábrica exige).</summary>
public sealed class FabricaComKestrel(ApiFixture api) : WebApplicationFactory<Program>
{
    private IHost? _deVerdade;

    public Uri Endereco()
    {
        _ = Services; // cria os dois servidores
        return new Uri(_deVerdade!.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First());
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder) => api.Configurar(builder);

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var emMemoria = builder.Build();
        builder.ConfigureWebHost(host => host.UseKestrel().UseUrls("http://127.0.0.1:0"));
        _deVerdade = builder.Build();
        _deVerdade.Start();
        emMemoria.Start();
        return emMemoria;
    }

    public override async ValueTask DisposeAsync()
    {
        if (_deVerdade is not null)
        {
            await _deVerdade.StopAsync();
            _deVerdade.Dispose();
        }
        await base.DisposeAsync();
    }
}
