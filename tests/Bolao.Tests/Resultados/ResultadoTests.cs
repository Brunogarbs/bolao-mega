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
        Resultado.InformadoManualmente(Loteria.MegaSena, 3000, dezenas ?? [1, 2, 3, 4, 5, 6], Ana, Agora, new DateOnly(2027, 1, 10));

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
    public void Quem_informou_pode_corrigir_mantendo_a_data_do_sorteio()
    {
        var resultado = DaAna();

        resultado.InformarManualmente([7, 8, 9, 10, 11, 12], Ana, Agora.AddHours(1));

        Assert.Equal([7, 8, 9, 10, 11, 12], resultado.Dezenas);
        Assert.Equal(new DateOnly(2027, 1, 10), resultado.DataDoSorteio);
        Assert.Equal(Agora.AddHours(1), resultado.RegistradoEm);
    }

    [Fact]
    public void Outro_organizador_com_as_mesmas_dezenas_so_confirma()
    {
        var resultado = DaAna();

        resultado.InformarManualmente([6, 5, 4, 3, 2, 1], Beto, Agora.AddHours(1));

        Assert.Equal(Ana, resultado.RegistradoPorId);
        Assert.Equal(Agora, resultado.RegistradoEm);
    }

    [Fact]
    public void So_quem_informou_limpa_e_nunca_o_oficial()
    {
        var digitado = DaAna();
        digitado.GarantirQuePodeSerLimpoPor(Ana);
        Assert.Throws<RegraDeNegocioException>(() => digitado.GarantirQuePodeSerLimpoPor(Beto));

        digitado.AtualizarPelaApi([7, 8, 9, 10, 11, 12], Agora);

        Assert.False(digitado.PodeSerCorrigidoPor(Ana));
        Assert.Throws<RegraDeNegocioException>(() => digitado.GarantirQuePodeSerLimpoPor(Ana));
    }

    [Fact]
    public void Reserva_substitui_o_digitado_e_qualquer_organizador_corrige()
    {
        var resultado = DaAna();

        Assert.True(resultado.AtualizarPelaReserva([7, 8, 9, 10, 11, 12], Agora));
        Assert.Equal(FonteDoResultado.Reserva, resultado.Fonte);
        Assert.Null(resultado.RegistradoPorId);
        Assert.Throws<RegraDeNegocioException>(() => resultado.GarantirQuePodeSerLimpoPor(Ana));

        resultado.InformarManualmente([7, 8, 9, 10, 11, 13], Beto, Agora);

        Assert.Equal(FonteDoResultado.Manual, resultado.Fonte);
        Assert.True(resultado.PodeSerLimpoPor(Beto));
        Assert.False(resultado.PodeSerCorrigidoPor(Ana));
    }

    [Fact]
    public void Reserva_nao_desfaz_a_correcao_nem_o_oficial()
    {
        var resultado = Resultado.ObtidoDaReserva(Loteria.MegaSena, 3000, [7, 8, 9, 10, 11, 12], Agora);
        resultado.InformarManualmente([7, 8, 9, 10, 11, 13], Beto, Agora);
        resultado.InformarManualmente([7, 8, 9, 10, 11, 14], Beto, Agora);

        Assert.False(resultado.AtualizarPelaReserva([7, 8, 9, 10, 11, 12], Agora));
        Assert.Equal([7, 8, 9, 10, 11, 14], resultado.Dezenas);
        // A reserva se corrigiu: deixa de haver divergência.
        Assert.True(resultado.AtualizarPelaReserva([7, 8, 9, 10, 11, 14], Agora));
        Assert.Equal(FonteDoResultado.Reserva, resultado.Fonte);

        resultado.AtualizarPelaApi([1, 2, 3, 4, 5, 6], Agora);

        Assert.False(resultado.AtualizarPelaReserva([7, 8, 9, 10, 11, 12], Agora));
        Assert.Equal([1, 2, 3, 4, 5, 6], resultado.Dezenas);
    }

    [Fact]
    public void Outro_organizador_nao_pode_trocar_as_dezenas() =>
        Assert.Throws<RegraDeNegocioException>(() => DaAna().InformarManualmente([7, 8, 9, 10, 11, 12], Beto, Agora));

    [Fact]
    public void Resultado_oficial_nao_pode_ser_alterado_manualmente()
    {
        var resultado = Resultado.ObtidoDaApi(Loteria.MegaSena, 3000, [1, 2, 3, 4, 5, 6], Agora);

        Assert.Throws<RegraDeNegocioException>(() => resultado.InformarManualmente([7, 8, 9, 10, 11, 12], Ana, Agora));
        resultado.InformarManualmente([1, 2, 3, 4, 5, 6], Ana, Agora); // confirmar é permitido
    }

    [Fact]
    public void Api_prevalece_sobre_o_manual()
    {
        var resultado = DaAna();

        resultado.AtualizarPelaApi([7, 8, 9, 10, 11, 12], Agora.AddHours(2));

        Assert.Equal(FonteDoResultado.Api, resultado.Fonte);
        Assert.Null(resultado.RegistradoPorId);
        Assert.Equal([7, 8, 9, 10, 11, 12], resultado.Dezenas);
    }

    [Fact]
    public void Dezenas_invalidas_lancam() =>
        Assert.Throws<RegraDeNegocioException>(() => DaAna([1, 2, 3, 4, 5, 5]));

    [Fact]
    public void Concurso_invalido_lanca() =>
        Assert.Throws<RegraDeNegocioException>(() =>
            Resultado.ObtidoDaApi(Loteria.MegaSena, 0, [1, 2, 3, 4, 5, 6], Agora));
}
