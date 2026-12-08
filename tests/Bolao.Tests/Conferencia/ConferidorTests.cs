using Bolao.Domain.Conferencia;

namespace Bolao.Tests.Conferencia;

public class ConferidorTests
{
    private static readonly DezenasSorteadas Resultado = new([4, 8, 15, 16, 23, 42]);

    [Fact]
    public void Conta_acertos_e_destaca_as_dezenas_acertadas()
    {
        var jogo = Conferidor.ConferirJogo(new JogoParaConferir(1, [42, 1, 8, 2, 15, 3]), Resultado);

        Assert.Equal(3, jogo.Acertos);
        Assert.Equal([8, 15, 42], jogo.DezenasAcertadas);
        Assert.Equal([1, 2, 3, 8, 15, 42], jogo.Dezenas);
        Assert.Equal(FaixasPremiadas.Nenhuma, jogo.Faixas);
    }

    [Fact]
    public void Jogo_de_8_dezenas_com_sena_ganha_varias_faixas()
    {
        var jogo = Conferidor.ConferirJogo(new JogoParaConferir(1, [4, 8, 15, 16, 23, 42, 50, 60]), Resultado);

        Assert.Equal(6, jogo.Acertos);
        Assert.Equal(new FaixasPremiadas(1, 12, 15), jogo.Faixas);
    }

    [Fact]
    public void Ordena_por_acertos_decrescente_e_no_empate_pelo_numero_do_jogo()
    {
        JogoParaConferir[] jogos =
        [
            new(1, [1, 2, 3, 4, 5, 6]),          // 1 acerto
            new(2, [4, 8, 15, 16, 1, 2]),        // 4 acertos (quadra)
            new(3, [4, 8, 15, 16, 23, 42]),      // 6 acertos (sena)
            new(4, [4, 8, 15, 16, 3, 5]),        // 4 acertos (quadra)
            new(5, [10, 11, 12, 13, 14, 17]),    // 0 acertos
            new(6, [4, 8, 15, 16, 23, 1]),       // 5 acertos (quina)
        ];

        var conferidos = Conferidor.Conferir(jogos.Reverse(), Resultado);

        Assert.Equal([3, 6, 2, 4, 1, 5], conferidos.Select(j => j.Numero));
        Assert.Equal([6, 5, 4, 4, 1, 0], conferidos.Select(j => j.Acertos));
    }

    [Fact]
    public void Lista_vazia_devolve_vazio() =>
        Assert.Empty(Conferidor.Conferir([], Resultado));
}
