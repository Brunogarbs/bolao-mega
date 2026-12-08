using Bolao.Domain.Comum;

namespace Bolao.Domain.Jogos;

public static class PrecoDoJogo
{
    /// <summary>
    /// Um jogo de n dezenas equivale a C(n, 6) apostas simples.
    /// O preço da aposta simples vem de configuração (a Caixa reajusta), nunca de constante no código.
    /// </summary>
    public static long ApostasSimplesEquivalentes(int dezenasPorJogo)
    {
        MegaSena.GarantirQuantidadeDeDezenasPorJogo(dezenasPorJogo);
        return Combinatoria.Combinacoes(dezenasPorJogo, MegaSena.DezenasSorteadas);
    }

    /// <summary>preço(n) = C(n, 6) × preço da aposta simples.</summary>
    public static decimal Calcular(int dezenasPorJogo, decimal precoDaApostaSimples)
    {
        if (precoDaApostaSimples <= 0)
            throw new ArgumentOutOfRangeException(nameof(precoDaApostaSimples), precoDaApostaSimples, "O preço da aposta simples deve ser positivo.");

        return ApostasSimplesEquivalentes(dezenasPorJogo) * precoDaApostaSimples;
    }
}
