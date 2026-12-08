using Bolao.Domain.Comum;
using Bolao.Domain.Jogos;
using Bolao.Domain.Pagamentos;

namespace Bolao.Tests.Pagamentos;

public class ArrecadacaoTests
{
    [Fact]
    public void Total_e_valor_por_pessoa_vezes_pagantes() =>
        Assert.Equal(1_000m, Arrecadacao.Total(50m, 20));

    [Fact]
    public void Sem_pagantes_arrecada_zero() =>
        Assert.Equal(0m, Arrecadacao.Total(50m, 0));

    [Fact]
    public void Arrecadacao_alimenta_a_capacidade_do_bolao()
    {
        // 20 pessoas a R$ 50 em jogos de 8 dezenas (R$ 168): 5 jogos, sobram R$ 160.
        var capacidade = CapacidadeDoBolao.Calcular(Arrecadacao.Total(50m, 20), PrecoDoJogo.Calcular(8, 6m));

        Assert.Equal(5, capacidade.Jogos);
        Assert.Equal(160m, capacidade.Sobra);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-50")]
    [InlineData("50.005")]
    public void Valor_por_pessoa_invalido_lanca(string valor) =>
        Assert.Throws<RegraDeNegocioException>(() =>
            Arrecadacao.Total(decimal.Parse(valor, System.Globalization.CultureInfo.InvariantCulture), 10));

    [Fact]
    public void Pagantes_negativo_lanca() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Arrecadacao.Total(50m, -1));
}
