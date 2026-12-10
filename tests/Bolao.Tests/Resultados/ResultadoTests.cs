using Bolao.Domain.Comum;
using Bolao.Domain.Loterias;
using Bolao.Domain.Resultados;

namespace Bolao.Tests.Resultados;

public class ResultadoTests
{
    private static readonly DateTimeOffset Agora = new(2027, 1, 1, 2, 0, 0, TimeSpan.Zero);
    private static readonly Guid Ana = Guid.NewGuid();
    private static readonly Guid Beto = Guid.NewGuid();

    private static Resultado DaAna(int[]? dezenas = null) =>
        Resultado.InformadoManualmente(Guid.NewGuid(), Loteria.MegaSena, 3000, dezenas ?? [1, 2, 3, 4, 5, 6], Ana, Agora, new DateOnly(2027, 1, 10));

    [Fact]
    public void Guarda_dezenas_ordenadas_e_converte_para_conferencia()
    {
        var resultado = Resultado.ObtidoDaApi(Loteria.MegaDaVirada, 2955, [42, 4, 23, 8, 16, 15], Agora, new DateOnly(2026, 12, 31));

        Assert.Equal([4, 8, 15, 16, 23, 42], resultado.Dezenas);
        Assert.Equal([4, 8, 15, 16, 23, 42], resultado.ParaConferencia().Dezenas);
        Assert.Equal(FonteDoResultado.Api, resultado.Fonte);
        Assert.Null(resultado.RegistradoPorId);
    }

    [Fact]
    public void Manual_registra_quem_informou()
    {
        var resultado = DaAna();

        Assert.Equal(FonteDoResultado.Manual, resultado.Fonte);
        Assert.Equal(Ana, resultado.RegistradoPorId);
    }

    [Fact]
    public void Redigitar_troca_as_dezenas_e_mantem_a_data_do_sorteio()
    {
        var resultado = DaAna();

        resultado.Redigitar([7, 8, 9, 10, 11, 12], Beto, Agora.AddHours(1), dataDoSorteio: null, corrigeAReserva: false);

        Assert.Equal([7, 8, 9, 10, 11, 12], resultado.Dezenas);
        Assert.Equal(Beto, resultado.RegistradoPorId);
        Assert.Equal(new DateOnly(2027, 1, 10), resultado.DataDoSorteio);
        Assert.Equal(Agora.AddHours(1), resultado.RegistradoEm);
    }

    [Fact]
    public void O_buscado_nao_e_redigitado() =>
        Assert.Throws<InvalidOperationException>(() => Resultado.ObtidoDaReserva(Loteria.MegaSena, 3000, [1, 2, 3, 4, 5, 6], Agora)
            .Redigitar([7, 8, 9, 10, 11, 12], Ana, Agora, null, true));

    [Fact]
    public void Caixa_vale_mais_que_correcao_que_vale_mais_que_reserva_que_vale_mais_que_digitado()
    {
        var digitado = DaAna();
        var correcao = Resultado.InformadoManualmente(Guid.NewGuid(), Loteria.MegaSena, 3000, [1, 2, 3, 4, 5, 7], Ana, Agora, corrigeAReserva: true);
        var reserva = Resultado.ObtidoDaReserva(Loteria.MegaSena, 3000, [7, 8, 9, 10, 11, 12], Agora);
        var caixa = Resultado.ObtidoDaApi(Loteria.MegaSena, 3000, [7, 8, 9, 10, 11, 13], Agora);

        Assert.Null(Resultado.QueVale(null, null));
        Assert.Same(digitado, Resultado.QueVale(null, digitado));
        Assert.Same(reserva, Resultado.QueVale(reserva, digitado));
        Assert.Same(reserva, Resultado.QueVale(reserva, null));
        Assert.Same(correcao, Resultado.QueVale(reserva, correcao));
        Assert.Same(correcao, Resultado.QueVale(null, correcao));
        Assert.Same(caixa, Resultado.QueVale(caixa, correcao));
    }

    [Fact]
    public void So_o_digitado_se_limpa_e_o_oficial_nao_se_corrige()
    {
        var digitado = DaAna();
        var reserva = Resultado.ObtidoDaReserva(Loteria.MegaSena, 3000, [1, 2, 3, 4, 5, 6], Agora);
        var caixa = Resultado.ObtidoDaApi(Loteria.MegaSena, 3000, [1, 2, 3, 4, 5, 6], Agora);

        digitado.GarantirQuePodeSerLimpo();
        Assert.Throws<RegraDeNegocioException>(reserva.GarantirQuePodeSerLimpo);
        Assert.Throws<RegraDeNegocioException>(caixa.GarantirQuePodeSerLimpo);
        Assert.Equal([true, true, false], new[] { digitado, reserva, caixa }.Select(r => r.PodeSerCorrigido));
    }

    [Fact]
    public void Reserva_se_corrige_mas_nao_muda_o_oficial()
    {
        var resultado = Resultado.ObtidoDaReserva(Loteria.MegaSena, 3000, [7, 8, 9, 10, 11, 12], Agora);

        resultado.AtualizarPelaReserva([12, 11, 10, 9, 8, 7], Agora.AddHours(1));
        Assert.Equal(Agora, resultado.RegistradoEm);
        resultado.AtualizarPelaReserva([7, 8, 9, 10, 11, 13], Agora.AddHours(1));
        Assert.Equal([7, 8, 9, 10, 11, 13], resultado.Dezenas);

        resultado.AtualizarPelaApi([1, 2, 3, 4, 5, 6], Agora.AddHours(2));
        resultado.AtualizarPelaReserva([7, 8, 9, 10, 11, 12], Agora.AddHours(3));
        Assert.Equal(FonteDoResultado.Api, resultado.Fonte);
        Assert.Equal([1, 2, 3, 4, 5, 6], resultado.Dezenas);
    }

    [Fact]
    public void Dezenas_invalidas_lancam() =>
        Assert.Throws<RegraDeNegocioException>(() => DaAna([1, 2, 3, 4, 5, 5]));

    [Fact]
    public void Concurso_invalido_lanca() =>
        Assert.Throws<RegraDeNegocioException>(() =>
            Resultado.ObtidoDaApi(Loteria.MegaSena, 0, [1, 2, 3, 4, 5, 6], Agora));
}
