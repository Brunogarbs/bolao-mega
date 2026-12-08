using System.Globalization;
using Bolao.Domain.Jogos;

namespace Bolao.Tests.Jogos;

public class PrecoDoJogoTests
{
    private const decimal ApostaSimples2026 = 6.00m;

    // Tabela do escopo (aposta simples a R$ 6,00).
    [Theory]
    [InlineData(6, 1, "6.00")]
    [InlineData(7, 7, "42.00")]
    [InlineData(8, 28, "168.00")]
    [InlineData(9, 84, "504.00")]
    [InlineData(10, 210, "1260.00")]
    [InlineData(11, 462, "2772.00")]
    [InlineData(12, 924, "5544.00")]
    [InlineData(13, 1_716, "10296.00")]
    [InlineData(14, 3_003, "18018.00")]
    [InlineData(15, 5_005, "30030.00")]
    [InlineData(16, 8_008, "48048.00")]
    [InlineData(17, 12_376, "74256.00")]
    [InlineData(18, 18_564, "111384.00")]
    [InlineData(19, 27_132, "162792.00")]
    [InlineData(20, 38_760, "232560.00")]
    public void Preco_segue_a_tabela_do_escopo(int dezenas, long combinacoes, string precoEsperado)
    {
        Assert.Equal(combinacoes, PrecoDoJogo.ApostasSimplesEquivalentes(dezenas));
        Assert.Equal(decimal.Parse(precoEsperado, CultureInfo.InvariantCulture), PrecoDoJogo.Calcular(dezenas, ApostaSimples2026));
    }

    [Fact]
    public void Preco_usa_o_valor_da_aposta_simples_informado() =>
        Assert.Equal(35.00m, PrecoDoJogo.Calcular(7, 5.00m));

    [Theory]
    [InlineData(5)]
    [InlineData(21)]
    public void Modalidade_fora_de_6_a_20_lanca(int dezenas) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => PrecoDoJogo.Calcular(dezenas, ApostaSimples2026));

    [Theory]
    [InlineData(0)]
    [InlineData(-6)]
    public void Preco_da_aposta_simples_deve_ser_positivo(decimal preco) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => PrecoDoJogo.Calcular(6, preco));
}
