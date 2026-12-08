using Bolao.Domain.Jogos;

namespace Bolao.Tests.Jogos;

public class ValidadorDeJogoTests
{
    private static readonly DateTimeOffset Prazo = new(2026, 12, 31, 12, 0, 0, TimeSpan.FromHours(-3));
    private static readonly DateTimeOffset AntesDoPrazo = Prazo.AddHours(-1);

    private static ValidacaoDeJogo Validar(int[] dezenas, int modalidade = 6, DateTimeOffset? agora = null, IReadOnlySet<string>? chaves = null) =>
        ValidadorDeJogo.Validar(dezenas, modalidade, Prazo, agora ?? AntesDoPrazo, chaves);

    [Fact]
    public void Jogo_correto_e_valido_e_gera_chave_ordenada()
    {
        var resultado = Validar([42, 4, 23, 8, 16, 15]);

        Assert.True(resultado.Valido);
        Assert.Empty(resultado.Erros);
        Assert.Equal("04-08-15-16-23-42", resultado.Chave);
    }

    [Fact]
    public void Jogo_de_20_dezenas_na_modalidade_20_e_valido()
    {
        var resultado = Validar(Enumerable.Range(41, 20).ToArray(), modalidade: 20);

        Assert.True(resultado.Valido);
    }

    [Theory]
    [InlineData(new[] { 1, 2, 3, 4, 5 })]
    [InlineData(new[] { 1, 2, 3, 4, 5, 6, 7 })]
    public void Quantidade_diferente_da_modalidade_e_erro(int[] dezenas)
    {
        var resultado = Validar(dezenas);

        Assert.False(resultado.Valido);
        Assert.Contains(ErroDeJogo.QuantidadeDeDezenasDiferenteDaModalidade, resultado.Erros);
        Assert.Null(resultado.Chave);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(61)]
    [InlineData(-5)]
    public void Dezena_fora_de_1_a_60_e_erro(int dezenaInvalida)
    {
        var resultado = Validar([1, 2, 3, 4, 5, dezenaInvalida]);

        Assert.Equal([ErroDeJogo.DezenaForaDoIntervalo], resultado.Erros);
    }

    [Fact]
    public void Limites_1_e_60_sao_validos() =>
        Assert.True(Validar([1, 2, 3, 4, 5, 60]).Valido);

    [Fact]
    public void Dezena_repetida_e_erro()
    {
        var resultado = Validar([1, 2, 3, 4, 5, 5]);

        Assert.Equal([ErroDeJogo.DezenaRepetida], resultado.Erros);
        Assert.Null(resultado.Chave);
    }

    [Fact]
    public void Varios_erros_sao_reportados_juntos()
    {
        var resultado = Validar([0, 0, 3], agora: Prazo);

        Assert.Equal(
            [ErroDeJogo.QuantidadeDeDezenasDiferenteDaModalidade, ErroDeJogo.DezenaForaDoIntervalo, ErroDeJogo.DezenaRepetida, ErroDeJogo.PrazoEncerrado],
            resultado.Erros);
    }

    [Fact]
    public void Jogo_repetido_no_bolao_mesmo_em_outra_ordem_e_erro()
    {
        var chaves = new HashSet<string> { "04-08-15-16-23-42" };

        var resultado = Validar([16, 15, 4, 42, 8, 23], chaves: chaves);

        Assert.False(resultado.Valido);
        Assert.Equal([ErroDeJogo.JogoRepetidoNoBolao], resultado.Erros);
        Assert.Equal("04-08-15-16-23-42", resultado.Chave);
    }

    [Fact]
    public void Jogo_repetido_apos_o_prazo_acusa_os_dois_erros()
    {
        var chaves = new HashSet<string> { "01-02-03-04-05-06" };

        var resultado = Validar([1, 2, 3, 4, 5, 6], agora: Prazo, chaves: chaves);

        Assert.Equal([ErroDeJogo.JogoRepetidoNoBolao, ErroDeJogo.PrazoEncerrado], resultado.Erros);
    }

    [Fact]
    public void Dezenas_invalidas_nao_sao_checadas_contra_os_jogos_do_bolao()
    {
        var chaves = new HashSet<string> { "01-02-03-04-05-05" };

        Assert.Equal([ErroDeJogo.DezenaRepetida], Validar([1, 2, 3, 4, 5, 5], chaves: chaves).Erros);
    }

    [Fact]
    public void Jogo_diferente_dos_existentes_e_valido()
    {
        var chaves = new HashSet<string> { "04-08-15-16-23-42" };

        Assert.True(Validar([4, 8, 15, 16, 23, 43], chaves: chaves).Valido);
    }

    [Fact]
    public void Jogo_no_prazo_ou_depois_e_erro_mas_mantem_a_chave()
    {
        var noPrazo = Validar([1, 2, 3, 4, 5, 6], agora: Prazo);
        var depois = Validar([1, 2, 3, 4, 5, 6], agora: Prazo.AddMinutes(1));

        Assert.Equal([ErroDeJogo.PrazoEncerrado], noPrazo.Erros);
        Assert.Equal([ErroDeJogo.PrazoEncerrado], depois.Erros);
        Assert.Equal("01-02-03-04-05-06", noPrazo.Chave);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(21)]
    public void Modalidade_invalida_lanca(int modalidade) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Validar([1, 2, 3, 4, 5, 6], modalidade));
}
