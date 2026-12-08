using Bolao.Domain.Comprovantes;
using Bolao.Domain.Comum;

namespace Bolao.Tests.Comprovantes;

public class ComprovanteTests
{
    private static readonly DateTimeOffset Agora = new(2026, 12, 30, 12, 0, 0, TimeSpan.Zero);

    private static Comprovante Novo(string tipo = "image/jpeg", long tamanho = 500_000, string nome = "bilhete.jpg") =>
        new(Guid.NewGuid(), nome, tipo, tamanho, "boloes/x/bilhete.jpg", Guid.NewGuid(), Agora);

    [Theory]
    [InlineData("image/jpeg")]
    [InlineData("image/png")]
    [InlineData("application/pdf")]
    public void Aceita_imagem_e_pdf(string tipo) => Assert.Equal(tipo, Novo(tipo).TipoDeConteudo);

    [Fact]
    public void Recusa_outros_tipos() => Assert.Throws<RegraDeNegocioException>(() => Novo("application/zip"));

    [Theory]
    [InlineData(0)]
    [InlineData(Comprovante.TamanhoMaximoEmBytes + 1)]
    public void Recusa_tamanho_invalido(long tamanho) => Assert.Throws<RegraDeNegocioException>(() => Novo(tamanho: tamanho));

    [Fact]
    public void Aceita_exatamente_o_tamanho_maximo() =>
        Assert.Equal(Comprovante.TamanhoMaximoEmBytes, Novo(tamanho: Comprovante.TamanhoMaximoEmBytes).TamanhoEmBytes);

    [Fact]
    public void Recusa_nome_vazio() => Assert.Throws<RegraDeNegocioException>(() => Novo(nome: " "));
}
