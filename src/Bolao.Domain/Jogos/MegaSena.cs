namespace Bolao.Domain.Jogos;

/// <summary>Constantes das regras da Mega-Sena (inclui a Mega da Virada).</summary>
public static class MegaSena
{
    public const int MenorDezena = 1;
    public const int MaiorDezena = 60;

    /// <summary>Quantidade de dezenas sorteadas e de uma aposta simples.</summary>
    public const int DezenasSorteadas = 6;

    public const int MinimoDezenasPorJogo = 6;
    public const int MaximoDezenasPorJogo = 20;

    public static bool DezenaValida(int dezena) => dezena is >= MenorDezena and <= MaiorDezena;

    public static bool QuantidadeDeDezenasPorJogoValida(int dezenasPorJogo) =>
        dezenasPorJogo is >= MinimoDezenasPorJogo and <= MaximoDezenasPorJogo;

    internal static void GarantirQuantidadeDeDezenasPorJogo(int dezenasPorJogo)
    {
        if (!QuantidadeDeDezenasPorJogoValida(dezenasPorJogo))
            throw new ArgumentOutOfRangeException(
                nameof(dezenasPorJogo),
                dezenasPorJogo,
                $"A modalidade deve ter entre {MinimoDezenasPorJogo} e {MaximoDezenasPorJogo} dezenas por jogo.");
    }
}
