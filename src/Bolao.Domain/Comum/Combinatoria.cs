namespace Bolao.Domain.Comum;

public static class Combinatoria
{
    /// <summary>
    /// C(n, k): número de combinações de <paramref name="k"/> elementos entre <paramref name="n"/>.
    /// Devolve 0 quando k &lt; 0 ou k &gt; n. Cálculo inteiro e exato (sem ponto flutuante).
    /// </summary>
    public static long Combinacoes(int n, int k)
    {
        if (n < 0)
            throw new ArgumentOutOfRangeException(nameof(n), n, "n não pode ser negativo.");

        if (k < 0 || k > n)
            return 0;

        k = Math.Min(k, n - k);
        long resultado = 1;
        for (var i = 0; i < k; i++)
        {
            // Cada passo parcial já é C(n, i + 1), então a divisão é sempre exata.
            resultado = checked(resultado * (n - i)) / (i + 1);
        }

        return resultado;
    }
}
