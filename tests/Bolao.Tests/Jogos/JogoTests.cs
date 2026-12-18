using Bolao.Domain.Comum;
using Bolao.Domain.Jogos;

namespace Bolao.Tests.Jogos;

public class JogoTests
{
    private static readonly DateTimeOffset Agora = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    private static Jogo Novo(int[] dezenas, int modalidade = 6, int numero = 1) =>
        new(Guid.NewGuid(), Guid.NewGuid(), numero, dezenas, modalidade, Agora);

    [Fact]
    public void Ordena_as_dezenas_e_gera_a_chave()
    {
        var jogo = Novo([42, 4, 23, 8, 16, 15]);

        Assert.Equal([4, 8, 15, 16, 23, 42], jogo.Dezenas);
        Assert.Equal("04-08-15-16-23-42", jogo.Chave);
    }

    [Fact]
    public void Tamanho_diferente_do_bolao_lanca_ao_criar_e_ao_alterar()
    {
        Assert.Throws<RegraDeNegocioException>(() => Novo([1, 2, 3, 4, 5, 6, 7, 8, 9], modalidade: 6));

        var jogo = Novo([1, 2, 3, 4, 5, 6], modalidade: 6);
        Assert.Throws<RegraDeNegocioException>(() => jogo.AlterarDezenas([1, 2, 3, 4, 5, 6, 7], 6, Agora));
        Assert.Equal("01-02-03-04-05-06", jogo.Chave);
    }

    [Fact]
    public void Alterar_dezenas_recalcula_chave_e_data()
    {
        var jogo = Novo([1, 2, 3, 4, 5, 6], modalidade: 6);

        jogo.AlterarDezenas([10, 9, 8, 7, 6, 5], 6, Agora.AddHours(1));

        Assert.Equal("05-06-07-08-09-10", jogo.Chave);
        Assert.Equal(Agora.AddHours(1), jogo.AtualizadoEm);
        Assert.Equal(Agora, jogo.CriadoEm);
    }

    [Theory]
    [InlineData(new[] { 1, 2, 3, 4, 5 })]
    [InlineData(new[] { 0, 2, 3, 4, 5, 6 })]
    [InlineData(new[] { 1, 2, 3, 4, 5, 61 })]
    [InlineData(new[] { 1, 2, 3, 4, 5, 5 })]
    public void Dezenas_que_nenhum_jogo_pode_ter_lancam(int[] dezenas) =>
        Assert.Throws<RegraDeNegocioException>(() => Novo(dezenas));

    [Fact]
    public void Numero_deve_ser_positivo() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Novo([1, 2, 3, 4, 5, 6], numero: 0));

    [Fact]
    public void Marcar_apostado_guarda_a_primeira_data_e_desmarcar_limpa()
    {
        var jogo = Novo([1, 2, 3, 4, 5, 6]);
        Assert.False(jogo.Apostado);

        jogo.MarcarApostado(Agora);
        jogo.MarcarApostado(Agora.AddHours(1));
        Assert.True(jogo.Apostado);
        Assert.Equal(Agora, jogo.ApostadoEm);

        jogo.DesmarcarApostado();
        Assert.False(jogo.Apostado);
        Assert.Null(jogo.ApostadoEm);
    }

    [Fact]
    public void Jogo_apostado_nao_muda_ate_desmarcar()
    {
        var jogo = Novo([1, 2, 3, 4, 5, 6]);
        jogo.MarcarApostado(Agora);

        Assert.Throws<RegraDeNegocioException>(() => jogo.AlterarDezenas([7, 8, 9, 10, 11, 12], 6, Agora));
        Assert.Throws<RegraDeNegocioException>(jogo.GarantirQuePodeMudar);
        Assert.Equal("01-02-03-04-05-06", jogo.Chave);

        jogo.DesmarcarApostado();
        jogo.AlterarDezenas([7, 8, 9, 10, 11, 12], 6, Agora);
        Assert.Equal("07-08-09-10-11-12", jogo.Chave);
    }
}
