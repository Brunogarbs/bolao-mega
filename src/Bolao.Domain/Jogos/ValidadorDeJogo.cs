namespace Bolao.Domain.Jogos;

public static class ValidadorDeJogo
{
    /// <summary>
    /// Aplica as regras de validação de um jogo (escopo, "Validação de um jogo").
    /// </summary>
    /// <param name="dezenas">Dezenas informadas, em qualquer ordem.</param>
    /// <param name="dezenasPorJogo">Modalidade do bolão (6 a 20).</param>
    /// <param name="prazoParaJogos">Prazo do bolão; o jogo só pode ser criado/alterado antes dele.</param>
    /// <param name="agora">Momento da operação (injetado para manter o domínio determinístico).</param>
    /// <param name="chavesJaNoBolao">
    /// Chaves dos jogos já cadastrados no bolão. Ao alterar um jogo, o chamador deve excluir a chave
    /// do próprio jogo para não gerar aviso falso.
    /// </param>
    public static ValidacaoDeJogo Validar(
        IReadOnlyCollection<int> dezenas,
        int dezenasPorJogo,
        DateTimeOffset prazoParaJogos,
        DateTimeOffset agora,
        IReadOnlySet<string>? chavesJaNoBolao = null)
    {
        ArgumentNullException.ThrowIfNull(dezenas);
        MegaSena.GarantirQuantidadeDeDezenasPorJogo(dezenasPorJogo);

        var erros = new List<ErroDeJogo>();

        if (dezenas.Count != dezenasPorJogo)
            erros.Add(ErroDeJogo.QuantidadeDeDezenasDiferenteDaModalidade);

        if (dezenas.Any(d => !MegaSena.DezenaValida(d)))
            erros.Add(ErroDeJogo.DezenaForaDoIntervalo);

        if (dezenas.Distinct().Count() != dezenas.Count)
            erros.Add(ErroDeJogo.DezenaRepetida);

        if (agora >= prazoParaJogos)
            erros.Add(ErroDeJogo.PrazoEncerrado);

        var dezenasValidas = !erros.Any(e => e is not ErroDeJogo.PrazoEncerrado);
        var chave = dezenasValidas ? ChaveDoJogo.Gerar(dezenas) : null;

        var avisos = new List<AvisoDeJogo>();
        if (chave is not null && chavesJaNoBolao?.Contains(chave) == true)
            avisos.Add(AvisoDeJogo.JogoRepetidoNoBolao);

        return new ValidacaoDeJogo(erros, avisos, chave);
    }
}
