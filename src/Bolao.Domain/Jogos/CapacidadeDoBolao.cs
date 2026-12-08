namespace Bolao.Domain.Jogos;

/// <summary>Quantos jogos cabem no valor arrecadado e quanto sobra.</summary>
public sealed record CapacidadeDoBolao(long Jogos, decimal Sobra)
{
    /// <summary>jogos = floor(arrecadado ÷ preço do jogo); sobra = arrecadado − jogos × preço.</summary>
    public static CapacidadeDoBolao Calcular(decimal arrecadado, decimal precoDoJogo)
    {
        if (arrecadado < 0)
            throw new ArgumentOutOfRangeException(nameof(arrecadado), arrecadado, "O valor arrecadado não pode ser negativo.");
        if (precoDoJogo <= 0)
            throw new ArgumentOutOfRangeException(nameof(precoDoJogo), precoDoJogo, "O preço do jogo deve ser positivo.");

        var jogos = (long)decimal.Floor(arrecadado / precoDoJogo);
        return new CapacidadeDoBolao(jogos, arrecadado - jogos * precoDoJogo);
    }
}
