using Bolao.Domain.Comum;

namespace Bolao.Tests.Comum;

public class CombinatoriaTests
{
    [Theory]
    [InlineData(6, 6, 1)]
    [InlineData(7, 6, 7)]
    [InlineData(20, 6, 38_760)]
    [InlineData(60, 6, 50_063_860)]
    [InlineData(5, 0, 1)]
    [InlineData(0, 0, 1)]
    [InlineData(8, 2, 28)]
    public void Combinacoes_calcula_C_n_k(int n, int k, long esperado) =>
        Assert.Equal(esperado, Combinatoria.Combinacoes(n, k));

    [Theory]
    [InlineData(5, 6)]
    [InlineData(3, -1)]
    public void Combinacoes_fora_do_intervalo_e_zero(int n, int k) =>
        Assert.Equal(0, Combinatoria.Combinacoes(n, k));

    [Fact]
    public void Combinacoes_com_n_negativo_lanca() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Combinatoria.Combinacoes(-1, 0));
}
