using Bolao.Domain.Importacao;

namespace Bolao.Tests.Importacao;

public class LeitorDeDezenasTests
{
    [Theory]
    [InlineData("01-02-03-04-05-06")]
    [InlineData("1-2-3-4-5-6")]
    [InlineData("1,2,3,4,5,6")]
    [InlineData("1, 2, 3, 4, 5 e 6")]
    [InlineData("01 02 03  04 05 06")]
    [InlineData("01/02/03/04/05/06")]
    [InlineData("01.02.03.04.05.06")]
    [InlineData("1;2;3;4;5;6")]
    [InlineData("[01] [02] [03] [04] [05] [06]")]
    [InlineData("01 – 02 – 03 – 04 – 05 – 06")]
    [InlineData("010203040506")]
    [InlineData("10203040506")] // o Excel tirou o zero da frente
    [InlineData("Jogo 7: 01 02 03 04 05 06")]
    [InlineData("7) 01 02 03 04 05 06")]
    public void Le_as_dezenas_em_qualquer_formato(string texto) =>
        Assert.Equal([1, 2, 3, 4, 5, 6], LeitorDeDezenas.Ler(texto));

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    [InlineData("a definir")]
    [InlineData("D1 D2 D3 D4 D5 D6")]
    public void Sem_numero_devolve_vazio(string? texto) => Assert.Empty(LeitorDeDezenas.Ler(texto));

    [Fact]
    public void Numero_fora_do_intervalo_e_mantido_para_o_validador_acusar()
    {
        Assert.Equal([1, 2, 3, 4, 5, 61], LeitorDeDezenas.Ler("1 2 3 4 5 61"));
        Assert.Equal([1, int.MaxValue], LeitorDeDezenas.Ler("1 99999999999999"));
    }
}
