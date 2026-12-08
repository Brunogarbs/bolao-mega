using Bolao.Domain.Jogos;

namespace Bolao.Tests.Jogos;

public class CapacidadeDoBolaoTests
{
    [Fact]
    public void Calcula_jogos_que_cabem_e_sobra()
    {
        // R$ 1.000 em jogos de 8 dezenas (R$ 168): 5 jogos (840), sobram 160.
        var capacidade = CapacidadeDoBolao.Calcular(1_000m, 168m);

        Assert.Equal(5, capacidade.Jogos);
        Assert.Equal(160m, capacidade.Sobra);
    }

    [Fact]
    public void Valor_exato_nao_deixa_sobra()
    {
        var capacidade = CapacidadeDoBolao.Calcular(504m, 168m);

        Assert.Equal(3, capacidade.Jogos);
        Assert.Equal(0m, capacidade.Sobra);
    }

    [Fact]
    public void Arrecadado_menor_que_o_preco_nao_cabe_nenhum_jogo()
    {
        var capacidade = CapacidadeDoBolao.Calcular(100m, 168m);

        Assert.Equal(0, capacidade.Jogos);
        Assert.Equal(100m, capacidade.Sobra);
    }

    [Fact]
    public void Arrecadado_negativo_lanca() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => CapacidadeDoBolao.Calcular(-1m, 6m));

    [Fact]
    public void Preco_zero_lanca() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => CapacidadeDoBolao.Calcular(100m, 0m));
}
