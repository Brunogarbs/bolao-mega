using Bolao.Domain.Comum;
using Bolao.Domain.Pagamentos;

namespace Bolao.Tests.Pagamentos;

public class PixTests
{
    [Theory]
    [InlineData(TipoDeChavePix.Celular, "(11) 98765-4321", "+5511987654321")]
    [InlineData(TipoDeChavePix.Celular, "+55 11 98765-4321", "+5511987654321")]
    [InlineData(TipoDeChavePix.Cpf, "529.982.247-25", "52998224725")]
    [InlineData(TipoDeChavePix.Cnpj, "11.222.333/0001-81", "11222333000181")]
    [InlineData(TipoDeChavePix.Cnpj, "12.abc.345/01de-35", "12ABC34501DE35")] // exemplo da Receita para o CNPJ com letras
    [InlineData(TipoDeChavePix.Email, " Ana@Exemplo.com ", "ana@exemplo.com")]
    [InlineData(TipoDeChavePix.Aleatoria, "123E4567-E12B-12D1-A456-426655440000", "123e4567-e12b-12d1-a456-426655440000")]
    public void Chave_valida_fica_no_formato_do_banco_central(TipoDeChavePix tipo, string texto, string esperado) =>
        Assert.Equal(esperado, ChavePix.Ler(tipo, texto)?.Valor);

    [Theory]
    [InlineData(TipoDeChavePix.Celular, "(11) 3765-4321")]
    [InlineData(TipoDeChavePix.Celular, "52998224725")] // CPF no lugar do celular
    [InlineData(TipoDeChavePix.Cpf, "529.982.247-26")]
    [InlineData(TipoDeChavePix.Cpf, "11111111111")]
    [InlineData(TipoDeChavePix.Cpf, "11987654321")] // celular no lugar do CPF
    [InlineData(TipoDeChavePix.Cnpj, "11.222.333/0001-82")]
    [InlineData(TipoDeChavePix.Email, "ana@exemplo")]
    [InlineData(TipoDeChavePix.Email, "Ana <ana@exemplo.com>")]
    [InlineData(TipoDeChavePix.Aleatoria, "123")]
    [InlineData(TipoDeChavePix.Aleatoria, null)]
    public void Chave_invalida_e_recusada(TipoDeChavePix tipo, string? texto) => Assert.Null(ChavePix.Ler(tipo, texto));

    [Fact]
    public void Crc_confere_com_o_exemplo_do_manual_do_banco_central() =>
        Assert.Equal("1D3D", PixCopiaECola.Crc16(
            "00020126580014br.gov.bcb.pix0136123e4567-e12b-12d1-a456-4266554400005204000053039865802BR5913Fulano de Tal6008BRASILIA62070503***6304"));

    [Fact]
    public void Copia_e_cola_leva_chave_valor_e_nome_sem_acentos()
    {
        var codigo = PixCopiaECola.Gerar(ChavePix.Ler(TipoDeChavePix.Celular, "11987654321")!, "João D'Ávila", 50m);

        Assert.StartsWith("00020126360014br.gov.bcb.pix0114+551198765432152040000530398654" + "0550.00" + "5802BR5911JOAO DAVILA6006BRASIL62070503***6304", codigo);
        Assert.Equal(PixCopiaECola.Crc16(codigo[..^4]), codigo[^4..]);
    }

    [Fact]
    public void Nome_comprido_e_cortado_em_25_caracteres() =>
        Assert.Equal("MARIA APARECIDA DA SILVA", PixCopiaECola.NomeDoRecebedor("Maria Aparecida da Silva Sauro"));

    [Theory]
    [InlineData("0")]
    [InlineData("10.001")]
    public void Valor_invalido_lanca(string valor) =>
        Assert.Throws<RegraDeNegocioException>(() => PixCopiaECola.Gerar(
            ChavePix.Ler(TipoDeChavePix.Email, "a@b.co")!, "Ana", decimal.Parse(valor, System.Globalization.CultureInfo.InvariantCulture)));
}
