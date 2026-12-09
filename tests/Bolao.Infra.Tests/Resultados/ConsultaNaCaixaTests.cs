using System.Net;
using Bolao.Infra.Resultados;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace Bolao.Infra.Tests.Resultados;

public class ConsultaNaCaixaTests
{
    // Recortes de respostas reais do portal.
    private const string Virada = """
        {"acumulado":false,"dataApuracao":"01/01/2026","dezenasSorteadasOrdemSorteio":["59","21","32","13","33","09"],
         "listaDezenas":["09","13","21","32","33","59"],"numero":2955,"tipoJogo":"MEGA_SENA"}
        """;
    private const string SemSorteio = """{"exceptionMessage":"{\"Version\":{\"Major\":1},\"StatusCode\":404,\"ReasonPhrase\":\"\"}"}""";

    [Fact]
    public void Le_dezenas_e_data()
    {
        var lido = ConsultaNaCaixa.Ler(Virada, 2955);

        Assert.Equal(SituacaoDaConsulta.Encontrado, lido.Situacao);
        Assert.Equal([9, 13, 21, 32, 33, 59], lido.Dezenas);
        Assert.Equal(new DateOnly(2026, 1, 1), lido.DataDoSorteio);
    }

    [Fact]
    public void Concurso_sem_resultado_nao_e_falha() =>
        Assert.Equal(SituacaoDaConsulta.NaoSorteado, ConsultaNaCaixa.Ler(SemSorteio, 3200).Situacao);

    [Theory]
    [InlineData("<html>bloqueado</html>")]
    [InlineData("")]
    [InlineData("[]")]
    [InlineData("{\"exceptionMessage\":\"timeout\"}")]
    [InlineData("{\"numero\":2954,\"tipoJogo\":\"MEGA_SENA\",\"listaDezenas\":[\"01\",\"02\",\"03\",\"04\",\"05\",\"06\"]}")] // outro concurso
    [InlineData("{\"numero\":2955,\"tipoJogo\":\"QUINA\",\"listaDezenas\":[\"01\",\"02\",\"03\",\"04\",\"05\",\"06\"]}")]
    [InlineData("{\"numero\":2955,\"tipoJogo\":\"MEGA_SENA\",\"listaDezenas\":[\"01\",\"02\",\"03\"]}")]
    [InlineData("{\"numero\":2955,\"tipoJogo\":\"MEGA_SENA\",\"listaDezenas\":[\"00\",\"02\",\"03\",\"04\",\"05\",\"06\"]}")]
    [InlineData("{\"numero\":2955,\"tipoJogo\":\"MEGA_SENA\",\"listaDezenas\":null}")]
    public void Resposta_estranha_nunca_vira_resultado(string corpo) =>
        Assert.Equal(SituacaoDaConsulta.Falhou, ConsultaNaCaixa.Ler(corpo, 2955).Situacao);

    [Fact]
    public async Task Consultas_seguidas_viram_uma_so_e_caem_no_concurso_certo()
    {
        var caixa = new CaixaHttp();
        var relogio = new FakeTimeProvider();
        var consulta = new ConsultaComMemoria(
            new ConsultaNaCaixa(new HttpClient(caixa) { BaseAddress = new Uri(ConsultaNaCaixa.Endereco) }, NullLogger<ConsultaNaCaixa>.Instance), relogio);

        await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => consulta.ConsultarAsync(2955)));
        Assert.Equal([ConsultaNaCaixa.Endereco + "2955"], caixa.Pedidos);

        relogio.Advance(ConsultaComMemoria.Validade);
        Assert.Equal(SituacaoDaConsulta.Encontrado, (await consulta.ConsultarAsync(2955)).Situacao);
        Assert.Equal(2, caixa.Pedidos.Count);
    }

    private sealed class CaixaHttp : HttpMessageHandler
    {
        public List<string> Pedidos { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage pedido, CancellationToken ct)
        {
            lock (Pedidos)
                Pedidos.Add(pedido.RequestUri!.ToString());
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(Virada) });
        }
    }
}
