using System.Globalization;

namespace Bolao.Domain.Importacao;

public static class BuscaDeNome
{
    /// <summary>
    /// Acha de quem é o nome escrito na planilha, sem ligar para maiúsculas e acentos. Aceita só o começo do nome
    /// ("Bruno" para "Bruno Gabriel") desde que não haja dúvida; com dois candidatos, não escolhe nenhum.
    /// Para procurar vários nomes nas mesmas pessoas, use <see cref="Indexar"/>.
    /// </summary>
    public static T? Encontrar<T>(string nome, IEnumerable<T> pessoas, Func<T, IEnumerable<string>> nomesDaPessoa) where T : class =>
        Indexar(pessoas, nomesDaPessoa).Encontrar(nome);

    public static IndiceDeNomes<T> Indexar<T>(IEnumerable<T> pessoas, Func<T, IEnumerable<string>> nomesDaPessoa) where T : class =>
        new(pessoas, nomesDaPessoa);

    /// <summary>Sem acentos, maiúsculas nem espaços sobrando, para comparar ou procurar um pedaço.</summary>
    public static string Normalizar(string texto) => string.Join(' ', Palavras(texto));

    internal static bool ComecaIgual(string[] a, string[] b)
    {
        var menor = Math.Min(a.Length, b.Length);
        return menor > 0 && a.Take(menor).SequenceEqual(b.Take(menor));
    }

    // Tabela própria porque string.Normalize não separa acentos com InvariantGlobalization (Directory.Build.props).
    private const string ComAcento = "àáâãäçèéêëìíîïñòóôõöùúûü";
    private const string SemAcento = "aaaaaceeeeiiiinooooouuuu";

    internal static string[] Palavras(string texto)
    {
        var letras = texto.ToLowerInvariant()
            // Acento digitado à parte (comum em arquivos do Mac).
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            .Select(c => ComAcento.IndexOf(c) is >= 0 and var i ? SemAcento[i] : c);
        return string.Concat(letras).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
    }
}
