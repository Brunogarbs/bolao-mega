namespace Bolao.Domain.Jogos;

public enum ErroDeJogo
{
    QuantidadeDeDezenasDiferenteDaModalidade,
    DezenaForaDoIntervalo,
    DezenaRepetida,
    PrazoEncerrado,
}

public enum AvisoDeJogo
{
    /// <summary>Já existe jogo com as mesmas dezenas no bolão. Não impede o cadastro.</summary>
    JogoRepetidoNoBolao,
}

/// <param name="Chave">Chave do jogo; nula quando as dezenas são inválidas.</param>
public sealed record ValidacaoDeJogo(
    IReadOnlyList<ErroDeJogo> Erros,
    IReadOnlyList<AvisoDeJogo> Avisos,
    string? Chave)
{
    public bool Valido => Erros.Count == 0;
}
