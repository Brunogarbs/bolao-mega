using Bolao.Domain.Importacao;

namespace Bolao.Tests.Importacao;

public class DeteccaoDeColunasTests
{
    /// <summary>Uma linha por texto, células separadas por "|".</summary>
    private static Tabela Tabela(params string[] linhas) =>
        new("Teste", linhas.Select(l => l.Split('|').Select(c => c.Trim()).ToArray()).ToArray());

    private static ColunasDeJogos Detectar(Tabela tabela, int dezenasPorJogo = 6, params string[] nomes) =>
        DeteccaoDeColunas.Detectar(tabela, dezenasPorJogo, nomes).Colunas;

    [Fact]
    public void Planilha_cheia_de_texto_nao_prende_o_servidor()
    {
        var linha = new[] { "1", "2", "3", "4", "5", "6" }.Concat(Enumerable.Range(0, 94).Select(c => "zq" + c)).ToArray();
        var nomes = Enumerable.Range(0, 100).Select(i => "Pessoa Nome " + i).ToArray();
        var relogio = System.Diagnostics.Stopwatch.StartNew();

        DeteccaoDeColunas.Detectar(new Tabela("Cheia", Enumerable.Repeat(linha, 2_000).ToArray()), 6, nomes);

        // Levava 25 s; agora fica bem abaixo de 1 s. A folga é para máquina lenta.
        Assert.True(relogio.Elapsed < TimeSpan.FromSeconds(5), $"Levou {relogio.Elapsed.TotalSeconds:0.0} s.");
    }

    [Fact]
    public void Planilha_do_bolao_da_virada_com_uma_coluna_por_dezena()
    {
        var tabela = Tabela(
            "Nº|Quem escolheu|D1|D2|D3|D4|D5|D6|Status|Chave (auto)",
            "1|Bruno|4|8|15|16|23|42|ok|04-08-15-16-23-42",
            "2|Bruno|1|2|3|4|5|6|ok|01-02-03-04-05-06",
            "3|Vini|10|20|30|40|50||erro|",
            "4||||||||",
            "5||||||||");

        var colunas = Detectar(tabela);
        var jogos = LeituraDeJogos.Ler(tabela, colunas);

        Assert.Equal([2, 3, 4, 5, 6, 7], colunas.Dezenas);
        Assert.Equal(1, colunas.Pessoa);
        Assert.Equal([2, 3, 4], jogos.Select(j => j.Linha)); // linhas sem dezenas são puladas
        Assert.Equal(["Bruno", "Bruno", "Vini"], jogos.Select(j => j.Pessoa));
        Assert.Equal([10, 20, 30, 40, 50], jogos[2].Dezenas);
    }

    [Fact]
    public void Jogo_inteiro_em_uma_celula_com_titulo_antes_do_cabecalho()
    {
        var tabela = Tabela("Bolão da firma||", "||", "Data|Participante|Jogo", "01/12/2026|Ana|01-02-03-04-05-06", "02/12/2026|Beto|7,8,9,10,11,12");

        var colunas = Detectar(tabela);

        Assert.Equal([2], colunas.Dezenas);
        Assert.Equal(1, colunas.Pessoa);
        Assert.Equal(2, DeteccaoDeColunas.LinhaDoCabecalho(tabela, colunas.Dezenas));
    }

    [Fact]
    public void Numero_do_jogo_encostado_nas_dezenas_nao_vira_dezena()
    {
        var comCabecalho = Tabela("Jogo|D1|D2|D3|D4|D5|D6", "7|1|2|3|4|5|6", "9|11|12|13|14|15|16");
        var semCabecalho = Tabela("1|10|20|30|40|50|60", "2|11|12|13|14|15|16", "3|21|22|23|24|25|26");

        Assert.Equal([1, 2, 3, 4, 5, 6], Detectar(comCabecalho).Dezenas);
        Assert.Equal([1, 2, 3, 4, 5, 6], Detectar(semCabecalho).Dezenas);
    }

    [Fact]
    public void Jogos_de_outro_tamanho_sao_lidos_inteiros_em_vez_de_cortados()
    {
        var tabela = Tabela("D1|D2|D3|D4|D5|D6|D7|D8|D9", "1|12|13|24|25|36|37|48|49", "3|11|14|22|29|31|38|41|60");

        var jogos = LeituraDeJogos.Ler(tabela, Detectar(tabela, dezenasPorJogo: 6));

        Assert.All(jogos, j => Assert.Equal(9, j.Dezenas.Count));
        Assert.Equal(2, jogos.Count);
    }

    [Fact]
    public void Cabecalho_numerico_nao_vira_jogo()
    {
        var tabela = Tabela("Nome|1|2|3|4|5|6", "Ana|10|20|30|40|50|60");

        Assert.Equal([2], LeituraDeJogos.Ler(tabela, Detectar(tabela)).Select(j => j.Linha));
    }

    [Fact]
    public void Sem_cabecalho_acha_a_pessoa_pelos_nomes_dos_participantes()
    {
        var tabela = Tabela("x|joão|1 2 3 4 5 6", "y|Bruno|7 8 9 10 11 12");

        Assert.Equal(1, Detectar(tabela, 6, "João Silva", "Bruno Gabriel").Pessoa);
        Assert.Equal(1, Detectar(tabela, 6, "João", "joao", "Bruno", "bruno").Pessoa); // nome igual ao usuário
        Assert.Null(Detectar(tabela, 6, "Carla").Pessoa);
    }

    [Fact]
    public void Sem_jogos_nao_escolhe_coluna()
    {
        var colunas = Detectar(Tabela("Nome|Valor|Pago?", "Bruno|50|não", "Vini|50|sim"));

        Assert.Empty(colunas.Dezenas);
        Assert.Null(colunas.Pessoa);
    }
}
