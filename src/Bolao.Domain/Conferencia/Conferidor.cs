namespace Bolao.Domain.Conferencia;

public sealed record JogoParaConferir(int Numero, IReadOnlyCollection<int> Dezenas);

public sealed record JogoConferido(
    int Numero,
    IReadOnlyList<int> Dezenas,
    IReadOnlyList<int> DezenasAcertadas,
    FaixasPremiadas Faixas)
{
    public int Acertos => DezenasAcertadas.Count;
}

public static class Conferidor
{
    /// <summary>
    /// Confere os jogos contra o resultado. Ordem: acertos decrescente; no empate, número do jogo crescente.
    /// Os jogos devem ter sido validados antes (ver <see cref="Jogos.ValidadorDeJogo"/>).
    /// </summary>
    public static IReadOnlyList<JogoConferido> Conferir(IEnumerable<JogoParaConferir> jogos, DezenasSorteadas resultado)
    {
        ArgumentNullException.ThrowIfNull(jogos);
        ArgumentNullException.ThrowIfNull(resultado);

        return jogos
            .Select(jogo => ConferirJogo(jogo, resultado))
            .OrderByDescending(j => j.Acertos)
            .ThenBy(j => j.Numero)
            .ToList();
    }

    public static JogoConferido ConferirJogo(JogoParaConferir jogo, DezenasSorteadas resultado)
    {
        var dezenas = jogo.Dezenas.Order().ToArray();
        var acertadas = dezenas.Where(resultado.Contem).ToArray();
        var faixas = FaixasPremiadas.Calcular(dezenas.Length, acertadas.Length);
        return new JogoConferido(jogo.Numero, dezenas, acertadas, faixas);
    }
}
