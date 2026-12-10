namespace Bolao.Domain.Comum;

public static class Dinheiro
{
    /// <summary>O maior valor que o banco guarda, numeric(12,2). Não é regra do produto: só evita um erro 500.</summary>
    public const decimal Maximo = 9_999_999_999.99m;

    /// <summary>Idem para o preço da aposta simples, numeric(10,2).</summary>
    public const decimal MaximoDoPrecoDaAposta = 99_999_999.99m;

    /// <summary>Arredonda para baixo no centavo (trunca). Usado no rateio: nunca se paga mais do que entrou.</summary>
    public static decimal TruncarNoCentavo(decimal valor) =>
        decimal.Round(valor, 2, MidpointRounding.ToZero);

    public static bool EstaEmCentavos(decimal valor) => decimal.Round(valor, 2) == valor;
}
