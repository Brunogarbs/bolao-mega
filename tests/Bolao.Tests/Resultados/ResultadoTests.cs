using Bolao.Domain.Comum;
using Bolao.Domain.Loterias;
using Bolao.Domain.Resultados;

namespace Bolao.Tests.Resultados;

public class ResultadoTests
{
    private static readonly DateTimeOffset Agora = new(2027, 1, 1, 2, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Guarda_dezenas_ordenadas_e_converte_para_conferencia()
    {
        var resultado = new Resultado(Loteria.MegaDaVirada, 2955, [42, 4, 23, 8, 16, 15], FonteDoResultado.Api, Agora, new DateOnly(2026, 12, 31));

        Assert.Equal([4, 8, 15, 16, 23, 42], resultado.Dezenas);
        Assert.Equal([4, 8, 15, 16, 23, 42], resultado.ParaConferencia().Dezenas);
        Assert.Equal(new DateOnly(2026, 12, 31), resultado.DataDoSorteio);
    }

    [Fact]
    public void Corrigir_substitui_dezenas_e_fonte_mantendo_a_data_do_sorteio()
    {
        var resultado = new Resultado(Loteria.MegaSena, 3000, [1, 2, 3, 4, 5, 6], FonteDoResultado.Manual, Agora, new DateOnly(2027, 1, 10));

        resultado.Corrigir([7, 8, 9, 10, 11, 12], FonteDoResultado.Api, Agora.AddHours(1));

        Assert.Equal([7, 8, 9, 10, 11, 12], resultado.Dezenas);
        Assert.Equal(FonteDoResultado.Api, resultado.Fonte);
        Assert.Equal(new DateOnly(2027, 1, 10), resultado.DataDoSorteio);
    }

    [Fact]
    public void Dezenas_invalidas_lancam() =>
        Assert.Throws<RegraDeNegocioException>(() => new Resultado(Loteria.MegaSena, 1, [1, 2, 3, 4, 5, 5], FonteDoResultado.Manual, Agora));

    [Fact]
    public void Concurso_invalido_lanca() =>
        Assert.Throws<RegraDeNegocioException>(() => new Resultado(Loteria.MegaSena, 0, [1, 2, 3, 4, 5, 6], FonteDoResultado.Manual, Agora));
}
