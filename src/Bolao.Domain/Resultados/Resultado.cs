using Bolao.Domain.Comum;
using Bolao.Domain.Conferencia;
using Bolao.Domain.Loterias;

namespace Bolao.Domain.Resultados;

/// <summary>Resultado de um concurso, compartilhado por todos os bolões daquele concurso.</summary>
public sealed class Resultado : Entidade
{
    public Loteria Loteria { get; private init; }
    public int Concurso { get; private init; }

    /// <summary>As 6 dezenas sorteadas, em ordem crescente.</summary>
    public int[] Dezenas { get; private set; } = [];
    public FonteDoResultado Fonte { get; private set; }
    public DateOnly? DataDoSorteio { get; private set; }
    public DateTimeOffset RegistradoEm { get; private set; }

    private Resultado() { }

    public Resultado(Loteria loteria, int concurso, IEnumerable<int> dezenas, FonteDoResultado fonte, DateTimeOffset agora, DateOnly? dataDoSorteio = null)
    {
        if (concurso <= 0)
            throw new RegraDeNegocioException("Número do concurso inválido.");

        Loteria = loteria;
        Concurso = concurso;
        Corrigir(dezenas, fonte, agora, dataDoSorteio);
    }

    /// <summary>Substitui as dezenas (ex.: organizador corrigiu a digitação, ou a API confirmou).</summary>
    public void Corrigir(IEnumerable<int> dezenas, FonteDoResultado fonte, DateTimeOffset agora, DateOnly? dataDoSorteio = null)
    {
        Dezenas = [.. new DezenasSorteadas(dezenas).Dezenas];
        Fonte = fonte;
        DataDoSorteio = dataDoSorteio ?? DataDoSorteio;
        RegistradoEm = agora;
    }

    public DezenasSorteadas ParaConferencia() => new(Dezenas);
}
