using Bolao.Domain.Comum;
using Bolao.Domain.Jogos;

namespace Bolao.Domain.Conferencia;

/// <summary>As 6 dezenas sorteadas de um concurso: distintas, entre 1 e 60, guardadas em ordem crescente.</summary>
public sealed class DezenasSorteadas
{
    public IReadOnlyList<int> Dezenas { get; }

    public DezenasSorteadas(IEnumerable<int> dezenas)
    {
        ArgumentNullException.ThrowIfNull(dezenas);
        var lista = dezenas.ToList();

        if (lista.Count != MegaSena.DezenasSorteadas)
            throw new RegraDeNegocioException($"O resultado deve ter exatamente {MegaSena.DezenasSorteadas} dezenas.");
        if (lista.Any(d => !MegaSena.DezenaValida(d)))
            throw new RegraDeNegocioException($"As dezenas sorteadas devem estar entre {MegaSena.MenorDezena} e {MegaSena.MaiorDezena}.");
        if (lista.Distinct().Count() != lista.Count)
            throw new RegraDeNegocioException("O resultado não pode ter dezenas repetidas.");

        Dezenas = lista.Order().ToArray();
    }

    public bool Contem(int dezena) => Dezenas.Contains(dezena);
}
