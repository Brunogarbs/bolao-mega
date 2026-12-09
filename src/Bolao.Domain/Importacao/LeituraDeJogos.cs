namespace Bolao.Domain.Importacao;

/// <param name="Linha">Número da linha no arquivo, começando em 1.</param>
/// <param name="Texto">O que estava escrito, para mostrar quando não der para entender.</param>
public sealed record JogoLido(int Linha, string? Pessoa, IReadOnlyList<int> Dezenas, string Texto);

public static class LeituraDeJogos
{
    /// <summary>Lê os jogos das colunas escolhidas, pulando cabeçalho e linhas sem dezenas.</summary>
    public static IReadOnlyList<JogoLido> Ler(Tabela tabela, ColunasDeJogos colunas)
    {
        var jogos = new List<JogoLido>();
        if (colunas.Dezenas.Count == 0)
            return jogos;

        for (var i = DeteccaoDeColunas.InicioDosDados(tabela, colunas.Dezenas); i < tabela.Linhas.Count; i++)
        {
            var linha = tabela.Linhas[i];
            var celulas = colunas.Dezenas.Select(c => DeteccaoDeColunas.Celula(linha, c).Trim()).Where(c => c.Length > 0).ToArray();
            var dezenas = celulas.SelectMany(LeitorDeDezenas.Ler).ToArray();
            if (dezenas.Length == 0)
                continue;

            var pessoa = colunas.Pessoa is { } p ? DeteccaoDeColunas.Celula(linha, p).Trim() : "";
            jogos.Add(new JogoLido(i + 1, pessoa.Length == 0 ? null : pessoa, dezenas, string.Join(' ', celulas)));
        }
        return jogos;
    }
}
