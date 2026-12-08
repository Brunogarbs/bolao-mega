using Bolao.Domain.Comum;
using Bolao.Domain.Jogos;

namespace Bolao.Domain.Conferencia;

/// <summary>
/// Quantas apostas simples premiadas um jogo contém em cada faixa.
/// Um jogo de n dezenas com k acertos ganha:
/// senas = C(k,6); quinas = C(k,5)·C(n−k,1); quadras = C(k,4)·C(n−k,2).
/// </summary>
public sealed record FaixasPremiadas(long Senas, long Quinas, long Quadras)
{
    public static readonly FaixasPremiadas Nenhuma = new(0, 0, 0);

    public bool Premiado => Senas > 0 || Quinas > 0 || Quadras > 0;

    public static FaixasPremiadas Calcular(int dezenasNoJogo, int acertos)
    {
        MegaSena.GarantirQuantidadeDeDezenasPorJogo(dezenasNoJogo);
        if (acertos < 0 || acertos > MegaSena.DezenasSorteadas || acertos > dezenasNoJogo)
            throw new ArgumentOutOfRangeException(nameof(acertos), acertos, "Quantidade de acertos impossível para o jogo.");

        var erros = dezenasNoJogo - acertos;
        return new FaixasPremiadas(
            Senas: Combinatoria.Combinacoes(acertos, 6),
            Quinas: Combinatoria.Combinacoes(acertos, 5) * Combinatoria.Combinacoes(erros, 1),
            Quadras: Combinatoria.Combinacoes(acertos, 4) * Combinatoria.Combinacoes(erros, 2));
    }
}
