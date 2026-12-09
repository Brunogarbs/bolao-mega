using System.Globalization;

namespace Bolao.Domain.Importacao;

public static class BuscaDeNome
{
    /// <summary>
    /// Acha de quem é o nome escrito na planilha, sem ligar para maiúsculas e acentos. Aceita só o começo do nome
    /// ("Bruno" para "Bruno Gabriel") desde que não haja dúvida; com dois candidatos, não escolhe nenhum.
    /// </summary>
    public static T? Encontrar<T>(string nome, IEnumerable<T> pessoas, Func<T, IEnumerable<string>> nomesDaPessoa) where T : class
    {
        var procurado = Palavras(nome);
        if (procurado.Length == 0)
            return null;

        var candidatos = pessoas.Select(p => (Pessoa: p, Nomes: nomesDaPessoa(p).Select(Palavras).ToArray())).ToArray();
        var iguais = candidatos.Where(c => c.Nomes.Any(n => n.SequenceEqual(procurado))).ToArray();
        if (iguais.Length > 0)
            return iguais.Length == 1 ? iguais[0].Pessoa : null;

        var parecidos = candidatos.Where(c => c.Nomes.Any(n => ComecaIgual(n, procurado))).ToArray();
        return parecidos.Length == 1 ? parecidos[0].Pessoa : null;
    }

    /// <summary>Sem acentos, maiúsculas nem espaços sobrando, para comparar ou procurar um pedaço.</summary>
    public static string Normalizar(string texto) => string.Join(' ', Palavras(texto));

    private static bool ComecaIgual(string[] a, string[] b)
    {
        var menor = Math.Min(a.Length, b.Length);
        return menor > 0 && a.Take(menor).SequenceEqual(b.Take(menor));
    }

    // Tabela própria porque string.Normalize não separa acentos com InvariantGlobalization (Directory.Build.props).
    private const string ComAcento = "àáâãäçèéêëìíîïñòóôõöùúûü";
    private const string SemAcento = "aaaaaceeeeiiiinooooouuuu";

    private static string[] Palavras(string texto)
    {
        var letras = texto.ToLowerInvariant()
            // Acento digitado à parte (comum em arquivos do Mac).
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            .Select(c => ComAcento.IndexOf(c) is >= 0 and var i ? SemAcento[i] : c);
        return string.Concat(letras).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
    }
}
