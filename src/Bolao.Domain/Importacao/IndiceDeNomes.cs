namespace Bolao.Domain.Importacao;

/// <summary>
/// Nomes já normalizados e separados pela primeira palavra. Uma planilha pode ter centenas de milhares de células:
/// comparar cada uma com todas as pessoas, normalizando tudo de novo, prendia o servidor por dezenas de segundos.
/// </summary>
public sealed class IndiceDeNomes<T> where T : class
{
    private readonly Dictionary<string, List<(T Pessoa, string[] Nome)>> _porPrimeiraPalavra = [];

    internal IndiceDeNomes(IEnumerable<T> pessoas, Func<T, IEnumerable<string>> nomesDaPessoa)
    {
        foreach (var pessoa in pessoas)
            foreach (var nome in nomesDaPessoa(pessoa).Select(BuscaDeNome.Palavras).Where(n => n.Length > 0))
            {
                if (!_porPrimeiraPalavra.TryGetValue(nome[0], out var lista))
                    _porPrimeiraPalavra[nome[0]] = lista = [];
                lista.Add((pessoa, nome));
            }
    }

    /// <summary>Ver <see cref="BuscaDeNome.Encontrar"/>.</summary>
    public T? Encontrar(string nome)
    {
        var (procurado, candidatos) = Candidatos(nome);
        var iguais = candidatos.Where(c => c.Nome.SequenceEqual(procurado)).Select(c => c.Pessoa).Distinct(ReferenceEqualityComparer.Instance).ToArray();
        if (iguais.Length > 0)
            return iguais.Length == 1 ? (T?)iguais[0] : null;

        var parecidos = candidatos.Where(c => BuscaDeNome.ComecaIgual(c.Nome, procurado)).Select(c => c.Pessoa).Distinct(ReferenceEqualityComparer.Instance).ToArray();
        return parecidos.Length == 1 ? (T?)parecidos[0] : null;
    }

    /// <summary>Parece o nome de alguém, mesmo que haja dúvida de quem.</summary>
    public bool Parece(string nome)
    {
        var (procurado, candidatos) = Candidatos(nome);
        return candidatos.Any(c => BuscaDeNome.ComecaIgual(c.Nome, procurado));
    }

    private (string[] Procurado, IReadOnlyList<(T Pessoa, string[] Nome)> Candidatos) Candidatos(string nome)
    {
        var procurado = BuscaDeNome.Palavras(nome);
        return (procurado, procurado.Length > 0 && _porPrimeiraPalavra.TryGetValue(procurado[0], out var lista) ? lista : []);
    }
}
