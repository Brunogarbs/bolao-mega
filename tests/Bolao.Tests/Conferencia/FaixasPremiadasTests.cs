using Bolao.Domain.Conferencia;

namespace Bolao.Tests.Conferencia;

public class FaixasPremiadasTests
{
    [Theory]
    // Jogo simples
    [InlineData(6, 6, 1, 0, 0)]
    [InlineData(6, 5, 0, 1, 0)]
    [InlineData(6, 4, 0, 0, 1)]
    [InlineData(6, 3, 0, 0, 0)]
    [InlineData(6, 0, 0, 0, 0)]
    // Exemplo do escopo: 8 dezenas, 6 acertos → 1 sena, 12 quinas, 15 quadras
    [InlineData(8, 6, 1, 12, 15)]
    [InlineData(8, 5, 0, 3, 15)]
    [InlineData(8, 4, 0, 0, 6)]
    [InlineData(7, 6, 1, 6, 0)]
    [InlineData(7, 5, 0, 2, 5)]
    [InlineData(10, 4, 0, 0, 15)]
    [InlineData(20, 6, 1, 84, 1_365)]
    public void Calcula_senas_quinas_e_quadras(int dezenas, int acertos, long senas, long quinas, long quadras) =>
        Assert.Equal(new FaixasPremiadas(senas, quinas, quadras), FaixasPremiadas.Calcular(dezenas, acertos));

    [Fact]
    public void Premiado_so_com_alguma_faixa()
    {
        Assert.False(FaixasPremiadas.Calcular(6, 3).Premiado);
        Assert.True(FaixasPremiadas.Calcular(6, 4).Premiado);
    }

    [Theory]
    [InlineData(6, 7)]
    [InlineData(6, -1)]
    [InlineData(5, 3)]
    public void Combinacao_impossivel_lanca(int dezenas, int acertos) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => FaixasPremiadas.Calcular(dezenas, acertos));
}
