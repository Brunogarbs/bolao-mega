using System.Globalization;
using System.Text.RegularExpressions;
using Bolao.Domain.Jogos;

namespace Bolao.Domain.Importacao;

/// <param name="Dezenas">Uma coluna (o jogo inteiro em cada célula) ou várias (uma dezena por coluna). Vazio = não achou.</param>
/// <param name="Pessoa">Coluna com o nome de quem fez o jogo, se houver.</param>
public sealed record ColunasDeJogos(IReadOnlyList<int> Dezenas, int? Pessoa);

/// <param name="JogosCertos">Linhas com a quantidade exata de dezenas do bolão, válidas e sem repetição.</param>
/// <param name="JogosLegiveis">Linhas que parecem jogo, mesmo de outro tamanho.</param>
public sealed record Deteccao(ColunasDeJogos Colunas, int JogosCertos, int JogosLegiveis);

/// <summary>
/// Descobre em quais colunas estão os jogos e o nome da pessoa, olhando o conteúdo e, para desempatar, o cabeçalho.
/// É só um palpite: quem importa confere a prévia e pode trocar as colunas. Na dúvida prefere deixar
/// as linhas com erro a escolher dezenas erradas sem avisar.
/// </summary>
public static partial class DeteccaoDeColunas
{
    [GeneratedRegex(@"^(nomes?|quem.*|pessoas?|participantes?|apostador(es)?|jogador(es)?|autor(es)?|dono|amigos?)$", RegexOptions.IgnoreCase)]
    private static partial Regex CabecalhoDePessoa();

    /// <summary>Colunas numéricas comuns que não são dezena (número do jogo, valor...).</summary>
    [GeneratedRegex(@"^(n|n[º°o]\.?|#|id|jogos?|n[uú]mero( do jogo)?|seq.*|itens|item|linha|ordem|qtd.*|quantidade.*|acertos|valor.*|pre[cç]o.*|cotas?|concurso)$", RegexOptions.IgnoreCase)]
    private static partial Regex CabecalhoQueNaoEDezena();

    [GeneratedRegex(@"^\s*\d{1,2}\s*$")]
    private static partial Regex UmaDezena();

    public static Deteccao Detectar(Tabela tabela, int dezenasPorJogo, IReadOnlyCollection<string>? nomesConhecidos = null)
    {
        MegaSena.GarantirQuantidadeDeDezenasPorJogo(dezenasPorJogo);

        var melhor = new Deteccao(new ColunasDeJogos([], null), 0, 0);
        // Várias colunas primeiro: no empate com uma coluna só (ex.: "Chave"), são os dados originais.
        foreach (var dezenas in EmVariasColunas(tabela, dezenasPorJogo).Concat(EmUmaColuna(tabela)))
        {
            var lidos = LeituraDeJogos.Ler(tabela, new ColunasDeJogos(dezenas, null));
            var legiveis = lidos.Where(l => EhLegivel(l.Dezenas)).ToArray();
            var certos = legiveis.Count(l => l.Dezenas.Count == dezenasPorJogo);
            if ((certos, legiveis.Length).CompareTo((melhor.JogosCertos, melhor.JogosLegiveis)) > 0)
                melhor = new Deteccao(new ColunasDeJogos(dezenas, null), certos, legiveis.Length);
        }

        return melhor with { Colunas = melhor.Colunas with { Pessoa = ColunaDaPessoa(tabela, melhor.Colunas.Dezenas, nomesConhecidos ?? []) } };
    }

    /// <summary>Índice da linha de cabeçalho: a última preenchida antes do primeiro jogo.</summary>
    public static int? LinhaDoCabecalho(Tabela tabela, IReadOnlyList<int> colunasDasDezenas)
    {
        for (var i = InicioDosDados(tabela, colunasDasDezenas) - 1; i >= 0; i--)
            if (tabela.Linhas[i].Any(c => !string.IsNullOrWhiteSpace(c)))
                return i;
        return null;
    }

    internal static int InicioDosDados(Tabela tabela, IReadOnlyList<int> colunasDasDezenas)
    {
        for (var i = 0; i < tabela.Linhas.Count; i++)
        {
            var linha = tabela.Linhas[i];
            // Cabeçalho pode ter número ("D1" ou só "1"), então a linha com "Nome" nunca é jogo.
            if (EhCabecalho(linha))
                continue;
            var comecou = colunasDasDezenas.Count == 1
                ? LeitorDeDezenas.Ler(Celula(linha, colunasDasDezenas[0])).Length >= MegaSena.MinimoDezenasPorJogo
                : colunasDasDezenas.Any(c => UmaDezena().IsMatch(Celula(linha, c)));
            if (comecou)
                return i;
        }
        return tabela.Linhas.Count;
    }

    internal static string Celula(string[] linha, int coluna) => coluna < linha.Length ? linha[coluna] ?? "" : "";

    private static bool EhCabecalho(string[] linha) => linha.Any(c => c is not null && CabecalhoDePessoa().IsMatch(c.Trim()));

    private static bool EhLegivel(IReadOnlyList<int> dezenas) =>
        dezenas.Count is >= MegaSena.MinimoDezenasPorJogo and <= MegaSena.MaximoDezenasPorJogo
        && dezenas.All(MegaSena.DezenaValida) && dezenas.Distinct().Count() == dezenas.Count;

    private static IEnumerable<int[]> EmUmaColuna(Tabela tabela) =>
        Enumerable.Range(0, tabela.QuantidadeDeColunas).Select(c => new[] { c });

    /// <summary>Sequências de colunas vizinhas com uma dezena em cada célula.</summary>
    private static IEnumerable<int[]> EmVariasColunas(Tabela tabela, int dezenasPorJogo)
    {
        var inicio = Enumerable.Range(0, tabela.Linhas.Count).FirstOrDefault(
            i => !EhCabecalho(tabela.Linhas[i]) && tabela.Linhas[i].Count(c => UmaDezena().IsMatch(c ?? "")) >= MegaSena.MinimoDezenasPorJogo,
            tabela.Linhas.Count);
        var dados = tabela.Linhas.Skip(inicio).ToArray();
        var cabecalho = tabela.Linhas.Take(inicio).LastOrDefault(l => l.Any(c => !string.IsNullOrWhiteSpace(c))) ?? [];

        var sequencia = new List<int>();
        for (var c = 0; c <= tabela.QuantidadeDeColunas; c++)
        {
            if (c < tabela.QuantidadeDeColunas && PareceDezena(dados, cabecalho, c))
            {
                sequencia.Add(c);
                continue;
            }
            // Sobrou coluna: tira das pontas as que são contador (1, 2, 3...) ou valor fixo.
            while (sequencia.Count > dezenasPorJogo && EhContadorOuFixa(dados, sequencia[0]))
                sequencia.RemoveAt(0);
            while (sequencia.Count > dezenasPorJogo && EhContadorOuFixa(dados, sequencia[^1]))
                sequencia.RemoveAt(sequencia.Count - 1);
            if (sequencia.Count >= MegaSena.MinimoDezenasPorJogo)
                yield return [.. sequencia];
            sequencia.Clear();
        }
    }

    private static bool PareceDezena(string[][] dados, string[] cabecalho, int coluna)
    {
        if (CabecalhoQueNaoEDezena().IsMatch(Celula(cabecalho, coluna).Trim()))
            return false;
        var preenchidas = dados.Select(l => Celula(l, coluna)).Where(v => !string.IsNullOrWhiteSpace(v)).ToArray();
        var dezenas = preenchidas.Count(v => UmaDezena().IsMatch(v) && MegaSena.DezenaValida(int.Parse(v, CultureInfo.InvariantCulture)));
        return dezenas > 0 && dezenas * 2 >= preenchidas.Length;
    }

    private static bool EhContadorOuFixa(string[][] dados, int coluna)
    {
        var valores = dados.Select(l => Celula(l, coluna)).Where(v => UmaDezena().IsMatch(v))
            .Select(v => int.Parse(v, CultureInfo.InvariantCulture)).ToArray();
        if (valores.Length < 2)
            return false;
        var passos = valores.Zip(valores.Skip(1), (a, b) => b - a).Distinct().ToArray();
        return passos is [0] or [1];
    }

    private static int? ColunaDaPessoa(Tabela tabela, IReadOnlyList<int> dezenas, IReadOnlyCollection<string> nomesConhecidos)
    {
        if (dezenas.Count == 0)
            return null;
        var candidatas = Enumerable.Range(0, tabela.QuantidadeDeColunas).Except(dezenas).ToArray();

        if (LinhaDoCabecalho(tabela, dezenas) is { } cabecalho)
            foreach (var c in candidatas)
                if (CabecalhoDePessoa().IsMatch(Celula(tabela.Linhas[cabecalho], c).Trim()))
                    return c;

        var dados = tabela.Linhas.Skip(InicioDosDados(tabela, dezenas)).ToArray();
        foreach (var c in candidatas)
        {
            var nomes = dados.Select(l => Celula(l, c)).Where(v => !string.IsNullOrWhiteSpace(v)).ToArray();
            if (nomes.Length > 0 && nomes.Count(EhConhecido) * 2 >= nomes.Length)
                return c;
        }
        return null;

        // Um de cada vez: aqui basta parecer nome de alguém, mesmo que haja dois iguais.
        bool EhConhecido(string nome) => nomesConhecidos.Any(c => BuscaDeNome.Encontrar(nome, [c], x => [x]) is not null);
    }
}
