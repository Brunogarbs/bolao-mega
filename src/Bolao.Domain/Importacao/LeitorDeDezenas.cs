using System.Globalization;
using System.Text.RegularExpressions;
using Bolao.Domain.Jogos;

namespace Bolao.Domain.Importacao;

/// <summary>
/// Tira as dezenas de um texto em qualquer formato: "01-02-03", "1, 2, 3", "1 2 3", "01/02/03", "Jogo 1: 01 02 03"
/// ou tudo junto ("010203040506"). Não valida: devolve também números fora de 1–60, para o validador acusar.
/// </summary>
public static partial class LeitorDeDezenas
{
    // Daqui para cima um número só pode ser um jogo escrito sem separador.
    private const int MenorJogoSemSeparador = MegaSena.MinimoDezenasPorJogo * 2 - 1;
    private const int MaiorJogoSemSeparador = MegaSena.MaximoDezenasPorJogo * 2;

    [GeneratedRegex(@"^\s*(\p{L}[^:]*:|\d+\s*\))")]
    private static partial Regex Rotulo();

    // Número grudado em letra é rótulo ("D1", "n2"), não dezena.
    [GeneratedRegex(@"(?<![\p{L}0-9])[0-9]+")]
    private static partial Regex Numeros();

    public static int[] Ler(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return [];

        var numeros = Numeros().Matches(Rotulo().Replace(texto, "")).Select(m => m.Value).ToArray();
        if (numeros is [{ Length: >= MenorJogoSemSeparador and <= MaiorJogoSemSeparador } junto])
        {
            // O Excel come o zero da frente quando a célula é numérica: 010203040506 vira 10203040506.
            if (junto.Length % 2 != 0)
                junto = "0" + junto;
            return junto.Chunk(2).Select(par => int.Parse(par, CultureInfo.InvariantCulture)).ToArray();
        }

        // Número absurdo continua inválido, só não pode estourar o int.
        return numeros.Select(n => int.TryParse(n, CultureInfo.InvariantCulture, out var valor) ? valor : int.MaxValue).ToArray();
    }
}
