using System.Text;
using Bolao.Domain.Comprovantes;
using Bolao.Domain.Comum;

namespace Bolao.Tests.Comprovantes;

public class ComprovanteTests
{
    private static readonly DateTimeOffset Agora = new(2026, 12, 30, 12, 0, 0, TimeSpan.Zero);
    private const long Mega = 1024 * 1024;

    private static Comprovante Novo(string? tipo = "image/jpeg", long tamanho = 500_000, string nome = "bilhete.jpg") =>
        new(Guid.NewGuid(), nome, tipo, tamanho, Guid.NewGuid(), Agora);

    [Theory]
    [InlineData("image/jpeg")]
    [InlineData("image/png")]
    [InlineData("application/pdf")]
    public void Aceita_imagem_e_pdf(string tipo) => Assert.Equal(tipo, Novo(tipo).TipoDeConteudo);

    [Theory]
    [InlineData("application/zip")]
    [InlineData(null)]
    public void Recusa_outros_tipos(string? tipo) => Assert.Throws<RegraDeNegocioException>(() => Novo(tipo));

    [Theory]
    [InlineData(0)]
    [InlineData(Comprovante.TamanhoMaximoEmBytes + 1)]
    public void Recusa_tamanho_invalido(long tamanho) => Assert.Throws<RegraDeNegocioException>(() => Novo(tamanho: tamanho));

    [Fact]
    public void Aceita_exatamente_o_tamanho_maximo() =>
        Assert.Equal(Comprovante.TamanhoMaximoEmBytes, Novo(tamanho: Comprovante.TamanhoMaximoEmBytes).TamanhoEmBytes);

    [Fact]
    public void Recusa_nome_vazio() => Assert.Throws<RegraDeNegocioException>(() => Novo(nome: " "));

    [Fact]
    public void So_quem_enviou_ou_quem_criou_o_bolao_exclui()
    {
        var (comprovante, criador) = (Novo(), Guid.NewGuid());

        Assert.True(comprovante.PodeSerExcluidoPor(comprovante.EnviadoPorId, criador));
        Assert.True(comprovante.PodeSerExcluidoPor(criador, criador));
        Assert.False(comprovante.PodeSerExcluidoPor(Guid.NewGuid(), criador));
    }

    [Fact]
    public void Espaco_tem_limite_por_bolao_e_por_pessoa()
    {
        Comprovante.GarantirEspaco(19, 16 * Mega, 36 * Mega, 4 * Mega);

        Assert.Throws<RegraDeNegocioException>(() => Comprovante.GarantirEspaco(20, 0, 0, 1));
        Assert.Throws<RegraDeNegocioException>(() => Comprovante.GarantirEspaco(1, 20 * Mega, 0, 1));
        Assert.Throws<RegraDeNegocioException>(() => Comprovante.GarantirEspaco(1, 0, 40 * Mega, 1));
    }

    [Fact]
    public void Bolao_liberado_guarda_mais_bilhetes_mas_nao_mais_megabytes()
    {
        Comprovante.GarantirEspaco(99, 0, 0, 1, maximoNoBolao: 100);

        Assert.Throws<RegraDeNegocioException>(() => Comprovante.GarantirEspaco(100, 0, 0, 1, maximoNoBolao: 100));
        Assert.Throws<RegraDeNegocioException>(() => Comprovante.GarantirEspaco(1, 20 * Mega, 0, 1, maximoNoBolao: 100));
    }

    [Fact]
    public void Tipo_vem_do_conteudo_e_nao_do_nome()
    {
        Assert.Equal("image/jpeg", TipoDoArquivo.Detectar([0xFF, 0xD8, 0xFF, 0xE0]));
        Assert.Equal("image/png", TipoDoArquivo.Detectar([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]));
        Assert.Equal("image/webp", TipoDoArquivo.Detectar(Encoding.ASCII.GetBytes("RIFF1234WEBPVP8 ")));
        Assert.Equal("application/pdf", TipoDoArquivo.Detectar(Encoding.ASCII.GetBytes("%PDF-1.7")));
        Assert.Null(TipoDoArquivo.Detectar(Encoding.ASCII.GetBytes("<html><script>")));
        Assert.Null(TipoDoArquivo.Detectar(Encoding.ASCII.GetBytes("RIFF")));
        Assert.Null(TipoDoArquivo.Detectar([]));
    }
}
