using Bolao.Domain.Comum;
using Bolao.Domain.Conferencia;
using Bolao.Domain.Loterias;

namespace Bolao.Domain.Resultados;

/// <summary>
/// Resultado de um concurso, compartilhado por todos os bolões daquele concurso (de qualquer grupo).
/// Por isso a digitação manual é protegida: só quem informou pode corrigir, e o resultado oficial
/// (obtido da API) sempre prevalece e não pode ser alterado manualmente.
/// </summary>
public sealed class Resultado : Entidade
{
    public Loteria Loteria { get; private init; }
    public int Concurso { get; private init; }

    /// <summary>As 6 dezenas sorteadas, em ordem crescente.</summary>
    public int[] Dezenas { get; private set; } = [];
    public FonteDoResultado Fonte { get; private set; }

    /// <summary>Quem digitou o resultado (nulo quando veio da API).</summary>
    public Guid? RegistradoPorId { get; private set; }
    public DateOnly? DataDoSorteio { get; private set; }
    public DateTimeOffset RegistradoEm { get; private set; }

    private Resultado() { }

    private Resultado(Loteria loteria, int concurso)
    {
        if (concurso <= 0)
            throw new RegraDeNegocioException("Número do concurso inválido.");

        Loteria = loteria;
        Concurso = concurso;
    }

    public static Resultado InformadoManualmente(
        Loteria loteria, int concurso, IEnumerable<int> dezenas, Guid usuarioId, DateTimeOffset agora, DateOnly? dataDoSorteio = null)
    {
        var resultado = new Resultado(loteria, concurso);
        resultado.Definir(dezenas, FonteDoResultado.Manual, usuarioId, agora, dataDoSorteio);
        return resultado;
    }

    public static Resultado ObtidoDaApi(
        Loteria loteria, int concurso, IEnumerable<int> dezenas, DateTimeOffset agora, DateOnly? dataDoSorteio = null)
    {
        var resultado = new Resultado(loteria, concurso);
        resultado.Definir(dezenas, FonteDoResultado.Api, null, agora, dataDoSorteio);
        return resultado;
    }

    /// <summary>
    /// Informar as mesmas dezenas já registradas apenas confirma o resultado. Dezenas diferentes só
    /// podem ser gravadas por quem digitou o resultado, e nunca sobre o resultado oficial.
    /// </summary>
    public void InformarManualmente(IEnumerable<int> dezenas, Guid usuarioId, DateTimeOffset agora, DateOnly? dataDoSorteio = null)
    {
        var novas = new DezenasSorteadas(dezenas);
        if (novas.Dezenas.SequenceEqual(Dezenas))
            return;

        if (Fonte == FonteDoResultado.Api)
            throw new RegraDeNegocioException("O resultado oficial deste concurso já foi obtido e não pode ser alterado.");
        if (!PodeSerAlteradoPor(usuarioId))
            throw new RegraDeNegocioException("O resultado deste concurso já foi informado por outro organizador com dezenas diferentes.");

        Definir(novas.Dezenas, FonteDoResultado.Manual, usuarioId, agora, dataDoSorteio);
    }

    /// <summary>O resultado oficial sempre prevalece sobre a digitação manual.</summary>
    public void AtualizarPelaApi(IEnumerable<int> dezenas, DateTimeOffset agora, DateOnly? dataDoSorteio = null) =>
        Definir(dezenas, FonteDoResultado.Api, null, agora, dataDoSorteio);

    /// <summary>Só quem digitou troca ou limpa, e nunca o resultado oficial.</summary>
    public bool PodeSerAlteradoPor(Guid usuarioId) => Fonte == FonteDoResultado.Manual && RegistradoPorId == usuarioId;

    /// <summary>Limpar vale para todos os bolões do concurso, por isso segue a mesma regra da correção.</summary>
    public void GarantirQuePodeSerLimpoPor(Guid usuarioId)
    {
        if (Fonte == FonteDoResultado.Api)
            throw new RegraDeNegocioException("Este é o resultado oficial da Caixa e não pode ser limpo.");
        if (!PodeSerAlteradoPor(usuarioId))
            throw new RegraDeNegocioException("Só quem informou o resultado pode limpá-lo.");
    }

    public DezenasSorteadas ParaConferencia() => new(Dezenas);

    private void Definir(IEnumerable<int> dezenas, FonteDoResultado fonte, Guid? registradoPorId, DateTimeOffset agora, DateOnly? dataDoSorteio)
    {
        Dezenas = [.. new DezenasSorteadas(dezenas).Dezenas];
        Fonte = fonte;
        RegistradoPorId = registradoPorId;
        DataDoSorteio = dataDoSorteio ?? DataDoSorteio;
        RegistradoEm = agora;
    }
}
