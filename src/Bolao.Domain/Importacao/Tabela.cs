namespace Bolao.Domain.Importacao;

/// <summary>Uma aba de planilha (ou um CSV inteiro) já em texto. A linha 1 do arquivo é o índice 0.</summary>
/// <param name="Excedeu">true se a aba tem mais linhas do que o limite e o resto não foi lido.</param>
public sealed record Tabela(string Nome, IReadOnlyList<string[]> Linhas, bool Excedeu = false)
{
    public int QuantidadeDeColunas => Linhas.Count == 0 ? 0 : Linhas.Max(l => l.Length);
}
