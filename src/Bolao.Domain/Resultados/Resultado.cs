using Bolao.Domain.Comum;
using Bolao.Domain.Conferencia;
using Bolao.Domain.Loterias;

namespace Bolao.Domain.Resultados;

/// <summary>
/// Resultado de um concurso. O buscado (Caixa ou reserva) é compartilhado por todos os bolões do concurso; o
/// digitado vale só no bolão de quem digitou, senão um desconhecido poderia inventar o resultado dos outros.
/// Quando há os dois, <see cref="QueVale"/> decide.
/// </summary>
public sealed class Resultado : Entidade
{
    public Loteria Loteria { get; private init; }
    public int Concurso { get; private init; }

    /// <summary>O bolão em que o resultado digitado vale. Nulo no buscado, que vale para todos os do concurso.</summary>
    public Guid? BolaoId { get; private init; }

    /// <summary>As 6 dezenas sorteadas, em ordem crescente.</summary>
    public int[] Dezenas { get; private set; } = [];
    public FonteDoResultado Fonte { get; private set; }

    /// <summary>Quem digitou o resultado (nulo no buscado).</summary>
    public Guid? RegistradoPorId { get; private set; }
    public DateOnly? DataDoSorteio { get; private set; }

    /// <summary>Foi digitado para corrigir o da reserva: prevalece sobre ela (mas não sobre a Caixa).</summary>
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

    /// <param name="corrigeAReserva">Se a reserva já tinha respondido quando o organizador digitou.</param>
    public static Resultado InformadoManualmente(
        Guid bolaoId, Loteria loteria, int concurso, IEnumerable<int> dezenas, Guid usuarioId, DateTimeOffset agora,
        DateOnly? dataDoSorteio = null, bool corrigeAReserva = false)
    {
        var resultado = new Resultado(loteria, concurso) { BolaoId = bolaoId };
        resultado.Definir(dezenas, FonteDoResultado.Manual, usuarioId, agora, dataDoSorteio);
        resultado.CorrigeAReserva = corrigeAReserva;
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
    /// O que vale para um bolão: o da Caixa sempre; senão a correção de um organizador; senão o da reserva; por
    /// último, o digitado antes de qualquer busca.
    /// </summary>
    public static Resultado? QueVale(Resultado? buscado, Resultado? digitado) =>
        buscado is null || (digitado is not null && buscado.Fonte != FonteDoResultado.Api && digitado.CorrigeAReserva)
            ? digitado ?? buscado
            : buscado;

    /// <summary>Um organizador do bolão troca as dezenas digitadas.</summary>
    public void Redigitar(IEnumerable<int> dezenas, Guid usuarioId, DateTimeOffset agora, DateOnly? dataDoSorteio, bool corrigeAReserva)
    {
        if (Fonte != FonteDoResultado.Manual)
            throw new InvalidOperationException("Só o resultado digitado é redigitado; para corrigir o buscado, crie o do bolão.");
        Definir(dezenas, FonteDoResultado.Manual, usuarioId, agora, dataDoSorteio);
        CorrigeAReserva = corrigeAReserva;
    }

    /// <summary>O resultado oficial sempre prevalece.</summary>
    public void AtualizarPelaApi(IEnumerable<int> dezenas, DateTimeOffset agora, DateOnly? dataDoSorteio = null) =>
        Definir(dezenas, FonteDoResultado.Api, null, agora, dataDoSorteio);

    /// <summary>A reserva pode se corrigir, mas não muda o oficial.</summary>
    public void AtualizarPelaReserva(IEnumerable<int> dezenas, DateTimeOffset agora, DateOnly? dataDoSorteio = null)
    {
        var novas = new DezenasSorteadas(dezenas);
        if (Fonte == FonteDoResultado.Api || (Fonte == FonteDoResultado.Reserva && MesmasDezenas(novas.Dezenas)))
            return;
        Definir(novas.Dezenas, FonteDoResultado.Reserva, null, agora, dataDoSorteio);
    }

    public bool MesmasDezenas(IEnumerable<int> dezenas) => new DezenasSorteadas(dezenas).Dezenas.SequenceEqual(Dezenas);

    /// <summary>O oficial ninguém muda; o digitado e o da reserva, qualquer organizador do bolão.</summary>
    public bool PodeSerCorrigido => Fonte != FonteDoResultado.Api;

    /// <summary>Só o digitado: o que foi buscado voltaria na próxima busca.</summary>
    public bool PodeSerLimpo => Fonte == FonteDoResultado.Manual;

    public void GarantirQuePodeSerLimpo()
    {
        if (Fonte == FonteDoResultado.Api)
            throw new RegraDeNegocioException("Este é o resultado oficial da Caixa e não pode ser limpo.");
        if (Fonte == FonteDoResultado.Reserva)
            throw new RegraDeNegocioException("Este resultado foi buscado automaticamente: se estiver errado, corrija as dezenas.");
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
