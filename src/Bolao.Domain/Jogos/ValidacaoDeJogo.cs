namespace Bolao.Domain.Jogos;

public enum ErroDeJogo
{
    QuantidadeDeDezenasDiferenteDaModalidade,
    DezenaForaDoIntervalo,
    DezenaRepetida,

    /// <summary>Já existe jogo com as mesmas dezenas (em qualquer ordem) neste bolão.</summary>
    JogoRepetidoNoBolao,
    PrazoEncerrado,
}

/// <param name="Chave">Chave do jogo; nula quando as dezenas são inválidas.</param>
public sealed record ValidacaoDeJogo(IReadOnlyList<ErroDeJogo> Erros, string? Chave)
{
    public bool Valido => Erros.Count == 0;
}
