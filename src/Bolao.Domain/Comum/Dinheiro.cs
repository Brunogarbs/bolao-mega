namespace Bolao.Domain.Comum;

public static class Dinheiro
{
    /// <summary>Arredonda para baixo no centavo (trunca). Usado no rateio: nunca se paga mais do que entrou.</summary>
    public static decimal TruncarNoCentavo(decimal valor) =>
        decimal.Round(valor, 2, MidpointRounding.ToZero);

    public static bool EstaEmCentavos(decimal valor) => decimal.Round(valor, 2) == valor;
}
