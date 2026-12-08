using Bolao.Domain.Comum;
using Bolao.Domain.Rateio;

namespace Bolao.Tests.Rateio;

public class CalculadoraDeRateioTests
{
    private static readonly Guid Ana = Guid.NewGuid();
    private static readonly Guid Beto = Guid.NewGuid();
    private static readonly Guid Caio = Guid.NewGuid();

    [Fact]
    public void Divisao_exata_entre_pagantes()
    {
        var r = CalculadoraDeRateio.Calcular(900m, [new(Ana, true), new(Beto, true), new(Caio, true)]);

        Assert.Equal(3, r.Pagantes);
        Assert.Equal(300m, r.ValorPorPessoa);
        Assert.All(r.Partes, p => Assert.Equal(300m, p.Valor));
        Assert.Equal(0m, r.Sobra);
    }

    [Fact]
    public void Trunca_no_centavo_e_mostra_a_sobra()
    {
        var r = CalculadoraDeRateio.Calcular(100m, [new(Ana, true), new(Beto, true), new(Caio, true)]);

        Assert.Equal(33.33m, r.ValorPorPessoa);
        Assert.All(r.Partes, p => Assert.Equal(33.33m, p.Valor));
        Assert.Equal(0.01m, r.Sobra);
    }

    [Fact]
    public void Quem_nao_pagou_fica_fora_do_rateio()
    {
        var r = CalculadoraDeRateio.Calcular(500m, [new(Ana, true), new(Beto, false), new(Caio, true)]);

        Assert.Equal(2, r.Pagantes);
        Assert.Equal([Ana, Caio], r.Partes.Select(p => p.ParticipacaoId));
        Assert.Equal([Beto], r.NaoPagantes);
        Assert.Equal(250m, r.ValorPorPessoa);
    }

    [Theory]
    [InlineData("1234567.89", 7)]
    [InlineData("0.05", 3)]
    [InlineData("1000000.00", 47)]
    public void Soma_das_partes_mais_sobra_e_sempre_o_total(string total, int pagantes)
    {
        var valor = decimal.Parse(total, System.Globalization.CultureInfo.InvariantCulture);
        var participantes = Enumerable.Range(0, pagantes).Select(_ => new ParticipanteNoRateio(Guid.NewGuid(), true));

        var r = CalculadoraDeRateio.Calcular(valor, participantes);

        Assert.Equal(valor, r.Partes.Sum(p => p.Valor) + r.Sobra);
        Assert.InRange(r.Sobra, 0m, 0.01m * (pagantes - 1));
    }

    [Fact]
    public void Valor_zero_gera_partes_zeradas()
    {
        var r = CalculadoraDeRateio.Calcular(0m, [new(Ana, true)]);

        Assert.Equal(0m, r.ValorPorPessoa);
        Assert.Equal(0m, r.Sobra);
    }

    [Fact]
    public void Sem_pagantes_lanca() =>
        Assert.Throws<RegraDeNegocioException>(() =>
            CalculadoraDeRateio.Calcular(100m, [new(Ana, false), new(Beto, false)]));

    [Fact]
    public void Valor_negativo_lanca() =>
        Assert.Throws<RegraDeNegocioException>(() => CalculadoraDeRateio.Calcular(-1m, [new(Ana, true)]));

    [Fact]
    public void Valor_com_fracao_de_centavo_lanca() =>
        Assert.Throws<RegraDeNegocioException>(() => CalculadoraDeRateio.Calcular(10.005m, [new(Ana, true)]));

    [Fact]
    public void Participacao_repetida_lanca() =>
        Assert.Throws<RegraDeNegocioException>(() =>
            CalculadoraDeRateio.Calcular(100m, [new(Ana, true), new(Ana, true)]));
}
