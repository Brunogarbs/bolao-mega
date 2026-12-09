using Bolao.Domain.Importacao;

namespace Bolao.Tests.Importacao;

public class BuscaDeNomeTests
{
    private static string? Encontrar(string nome, params string[] pessoas) => BuscaDeNome.Encontrar(nome, pessoas, p => [p]);

    [Theory]
    [InlineData("JOAO SILVA")]
    [InlineData("  joão ")]
    [InlineData("João Silva Souza")]
    public void Ignora_maiuscula_acento_e_sobrenome_a_mais_ou_a_menos(string nome) =>
        Assert.Equal("João Silva", Encontrar(nome, "Maria", "João Silva"));

    [Fact]
    public void Nome_igual_ganha_de_parecido() => Assert.Equal("Ana", Encontrar("ana", "Ana Paula", "Ana"));

    [Fact]
    public void Na_duvida_nao_escolhe()
    {
        Assert.Null(Encontrar("Ana", "Ana Paula", "Ana Beatriz"));
        Assert.Null(Encontrar("Leandro", "Leh"));
        Assert.Null(Encontrar(" ", "Ana"));
    }
}
