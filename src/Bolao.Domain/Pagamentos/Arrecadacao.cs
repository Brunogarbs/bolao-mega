using Bolao.Domain.Comum;

namespace Bolao.Domain.Pagamentos;

public static class Arrecadacao
{
    /// <summary>
    /// Total arrecadado = valor por pessoa × pagantes. Todo participante do bolão paga o mesmo valor
    /// (ex.: R$ 50,00). O resultado alimenta <see cref="Jogos.CapacidadeDoBolao"/>.
    /// </summary>
    public static decimal Total(decimal valorPorPessoa, int pagantes)
    {
        GarantirValorPorPessoa(valorPorPessoa);
        if (pagantes < 0)
            throw new ArgumentOutOfRangeException(nameof(pagantes), pagantes, "A quantidade de pagantes não pode ser negativa.");

        return valorPorPessoa * pagantes;
    }

    public static void GarantirValorPorPessoa(decimal valorPorPessoa)
    {
        if (valorPorPessoa <= 0)
            throw new RegraDeNegocioException("O valor por pessoa deve ser positivo.");
        if (!Dinheiro.EstaEmCentavos(valorPorPessoa))
            throw new RegraDeNegocioException("O valor por pessoa deve ter no máximo duas casas decimais.");
    }
}
