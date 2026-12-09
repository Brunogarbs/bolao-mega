using Bolao.Domain.Comum;
using Bolao.Domain.Conferencia;
using Bolao.Domain.Loterias;

namespace Bolao.Domain.Resultados;

/// <summary>
/// Resultado de um concurso, compartilhado por todos os bolões daquele concurso (de qualquer grupo).
/// Por isso a digitação manual é protegida: só quem informou pode corrigir, e o resultado oficial
/// (obtido da API) sempre prevalece e não pode ser alterado manualmente. O da reserva não é oficial:
/// substitui o digitado, mas qualquer organizador pode corrigi-lo.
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

    /// <summary>O organizador trocou as dezenas da reserva: ela não volta a sobrescrever (só a Caixa).</summary>
    public bool CorrigeAReserva { get; private set; }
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

    public static Resultado ObtidoDaReserva(
        Loteria loteria, int concurso, IEnumerable<int> dezenas, DateTimeOffset agora, DateOnly? dataDoSorteio = null)
    {
        var resultado = new Resultado(loteria, concurso);
        resultado.Definir(dezenas, FonteDoResultado.Reserva, null, agora, dataDoSorteio);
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
        if (!PodeSerCorrigidoPor(usuarioId))
            throw new RegraDeNegocioException("O resultado deste concurso já foi informado por outro organizador com dezenas diferentes.");

        var corrigeAReserva = CorrigeAReserva || Fonte == FonteDoResultado.Reserva;
        Definir(novas.Dezenas, FonteDoResultado.Manual, usuarioId, agora, dataDoSorteio);
        CorrigeAReserva = corrigeAReserva;
    }

    /// <summary>O resultado oficial sempre prevalece sobre a digitação manual.</summary>
    public void AtualizarPelaApi(IEnumerable<int> dezenas, DateTimeOffset agora, DateOnly? dataDoSorteio = null) =>
        Definir(dezenas, FonteDoResultado.Api, null, agora, dataDoSorteio);

    /// <summary>
    /// A reserva prevalece sobre o que foi digitado antes dela, mas não sobre o oficial nem sobre a correção de um
    /// organizador. Devolve se o resultado que vale é o da reserva.
    /// </summary>
    public bool AtualizarPelaReserva(IEnumerable<int> dezenas, DateTimeOffset agora, DateOnly? dataDoSorteio = null)
    {
        var novas = new DezenasSorteadas(dezenas);
        var iguais = novas.Dezenas.SequenceEqual(Dezenas);
        if (Fonte == FonteDoResultado.Api || (CorrigeAReserva && !iguais))
            return false;
        if (Fonte != FonteDoResultado.Reserva || !iguais)
            Definir(novas.Dezenas, FonteDoResultado.Reserva, null, agora, dataDoSorteio);
        return true;
    }

    /// <summary>O digitado, só quem digitou; o da reserva, qualquer organizador; o oficial, ninguém.</summary>
    public bool PodeSerCorrigidoPor(Guid usuarioId) => Fonte == FonteDoResultado.Reserva || PodeSerLimpoPor(usuarioId);

    /// <summary>Só o digitado e só por quem digitou: o que foi buscado voltaria na próxima busca.</summary>
    public bool PodeSerLimpoPor(Guid usuarioId) => Fonte == FonteDoResultado.Manual && RegistradoPorId == usuarioId;

    public void GarantirQuePodeSerLimpoPor(Guid usuarioId)
    {
        if (Fonte == FonteDoResultado.Api)
            throw new RegraDeNegocioException("Este é o resultado oficial da Caixa e não pode ser limpo.");
        if (Fonte == FonteDoResultado.Reserva)
            throw new RegraDeNegocioException("Este resultado foi buscado automaticamente: se estiver errado, corrija as dezenas.");
        if (!PodeSerLimpoPor(usuarioId))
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
        CorrigeAReserva = false;
    }
}
