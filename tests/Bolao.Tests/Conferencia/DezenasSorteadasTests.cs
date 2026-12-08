using Bolao.Domain.Comum;
using Bolao.Domain.Conferencia;

namespace Bolao.Tests.Conferencia;

public class DezenasSorteadasTests
{
    [Fact]
    public void Guarda_as_dezenas_em_ordem_crescente() =>
        Assert.Equal([4, 8, 15, 16, 23, 42], new DezenasSorteadas([42, 23, 16, 15, 8, 4]).Dezenas);

    [Theory]
    [InlineData(new[] { 1, 2, 3, 4, 5 })]
    [InlineData(new[] { 1, 2, 3, 4, 5, 6, 7 })]
    [InlineData(new[] { 0, 2, 3, 4, 5, 6 })]
    [InlineData(new[] { 1, 2, 3, 4, 5, 61 })]
    [InlineData(new[] { 1, 2, 3, 4, 5, 5 })]
    public void Resultado_invalido_lanca(int[] dezenas) =>
        Assert.Throws<RegraDeNegocioException>(() => new DezenasSorteadas(dezenas));
}
