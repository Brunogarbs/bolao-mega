using Bolao.Domain.Resultados;
using Bolao.Infra.Resultados;

namespace Bolao.Infra.Tests.Resultados;

public class ConsultaNaLoteriasApiTests
{
    // Recortes de respostas reais.
    private const string Sorteado = """
        {"loteria":"megasena","concurso":2955,"data":"01/01/2026","dezenasOrdemSorteio":["59","21","32","13","33","09"],
         "dezenas":["09","13","21","32","33","59"],"proximoConcurso":2956}
        """;

    [Fact]
    public void Le_como_reserva_e_nao_como_oficial()
    {
        var lido = ConsultaNaLoteriasApi.Ler(Sorteado, 2955);

        Assert.Equal(SituacaoDaConsulta.Encontrado, lido.Situacao);
        Assert.Equal([9, 13, 21, 32, 33, 59], lido.Dezenas);
        Assert.Equal(new DateOnly(2026, 1, 1), lido.DataDoSorteio);
        Assert.Equal(FonteDoResultado.Reserva, lido.Fonte);
    }

    [Fact]
    public void Concurso_sem_resultado_nao_e_falha() =>
        Assert.Equal(SituacaoDaConsulta.NaoSorteado,
            ConsultaNaLoteriasApi.Ler("""{"status":404,"error":"Not Found","path":"/api/megasena/3100"}""", 3100).Situacao);

    [Theory]
    [InlineData("<html>No such app</html>")]
    [InlineData("{\"status\":500}")]
    [InlineData("{\"loteria\":\"megasena\",\"concurso\":2954,\"data\":\"01/01/2026\",\"dezenas\":[\"01\",\"02\",\"03\",\"04\",\"05\",\"06\"]}")] // outro concurso
    [InlineData("{\"loteria\":\"quina\",\"concurso\":2955,\"data\":\"01/01/2026\",\"dezenas\":[\"01\",\"02\",\"03\",\"04\",\"05\",\"06\"]}")]
    [InlineData("{\"loteria\":\"megasena\",\"concurso\":2955,\"data\":null,\"dezenas\":[\"01\",\"02\",\"03\",\"04\",\"05\",\"06\"]}")] // sem data
    [InlineData("{\"loteria\":\"megasena\",\"concurso\":2955,\"data\":\"01/01/2026\",\"dezenas\":[\"01\",\"01\",\"03\",\"04\",\"05\",\"06\"]}")]
    public void Resposta_estranha_nunca_vira_resultado(string corpo) =>
        Assert.Equal(SituacaoDaConsulta.Falhou, ConsultaNaLoteriasApi.Ler(corpo, 2955).Situacao);

    [Fact]
    public async Task So_pergunta_a_reserva_se_a_caixa_falhar()
    {
        var daReserva = ConsultaNaLoteriasApi.Ler(Sorteado, 2955);

        foreach (var respostaDaCaixa in new[] { ResultadoConsultado.NaoSorteado, daReserva with { Fonte = FonteDoResultado.Api } })
        {
            var reserva = new FonteFixa(daReserva);
            Assert.Same(respostaDaCaixa, await new ConsultaComReserva(new FonteFixa(respostaDaCaixa), reserva).ConsultarAsync(2955));
            Assert.Equal(0, reserva.Consultas);
        }

        Assert.Same(daReserva, await new ConsultaComReserva(new FonteFixa(ResultadoConsultado.Falhou), new FonteFixa(daReserva)).ConsultarAsync(2955));
    }

    private sealed class FonteFixa(ResultadoConsultado resposta) : IConsultaDeResultados
    {
        public int Consultas { get; private set; }

        public Task<ResultadoConsultado> ConsultarAsync(int concurso)
        {
            Consultas++;
            return Task.FromResult(resposta);
        }
    }
}
