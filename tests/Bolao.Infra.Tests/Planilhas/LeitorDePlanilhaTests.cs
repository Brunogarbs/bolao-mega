using System.IO.Compression;
using System.Text;
using Bolao.Domain.Importacao;
using Bolao.Infra.Planilhas;

namespace Bolao.Infra.Tests.Planilhas;

public class LeitorDePlanilhaTests
{
    private static IReadOnlyList<JogoLido> LerCsv(string texto, Encoding? codificacao = null)
    {
        var tabela = Assert.Single(LeitorDePlanilha.Ler((codificacao ?? Encoding.UTF8).GetBytes(texto), 6));
        return LeituraDeJogos.Ler(tabela, DeteccaoDeColunas.Detectar(tabela, 6).Colunas);
    }

    [Theory]
    [InlineData("Nome;Jogo\r\nJoão;01-02-03-04-05-06\r\n")]
    [InlineData("Nome;Jogo\nJoão;1,2,3,4,5,6")]
    [InlineData("Nome,Jogo\nJoão,\"1,2,3,4,5,6\"")]
    [InlineData("Nome,D1,D2,D3,D4,D5,D6\nJoão,1,2,3,4,5,6")]
    [InlineData("Nome\tJogo\nJoão\t1 2 3 4 5 6")]
    [InlineData("\"Nome\";\"Jogo\"\n\"João\";\"1\n2 3 4 5 6\"")]
    public void Csv_descobre_o_separador(string texto)
    {
        var jogo = Assert.Single(LerCsv(texto));

        Assert.Equal("João", jogo.Pessoa);
        Assert.Equal([1, 2, 3, 4, 5, 6], jogo.Dezenas);
    }

    [Fact]
    public void Csv_do_excel_em_portugues_mantem_os_acentos() =>
        Assert.Equal("João", Assert.Single(LerCsv("Nome;Jogo\r\nJoão;1-2-3-4-5-6", Encoding.Latin1)).Pessoa);

    [Fact]
    public void Xlsx_le_abas_numeros_textos_e_jogo_sem_separador()
    {
        var arquivo = Xlsx(
            ("Resumo", "<row r=\"1\"><c r=\"A1\" t=\"inlineStr\"><is><t>Bolão</t></is></c></row>"),
            ("Jogos", """
                <row r="1"><c r="A1" t="inlineStr"><is><t>Nome</t></is></c><c r="B1" t="inlineStr"><is><t>Jogo</t></is></c></row>
                <row r="3"><c r="A3" t="inlineStr"><is><t>Ana</t></is></c><c r="B3"><v>10203040506</v></c></row>
                """));

        var abas = LeitorDePlanilha.Ler(arquivo, 6);
        var jogo = Assert.Single(LeituraDeJogos.Ler(abas[1], DeteccaoDeColunas.Detectar(abas[1], 6).Colunas));

        Assert.Equal(["Resumo", "Jogos"], abas.Select(a => a.Nome));
        Assert.Equal((3, "Ana"), (jogo.Linha, jogo.Pessoa)); // o número da linha é o do Excel, mesmo com linha vazia no meio
        Assert.Equal([1, 2, 3, 4, 5, 6], jogo.Dezenas);
    }

    [Fact]
    public void Arquivo_que_nao_e_planilha_e_recusado_com_mensagem()
    {
        byte[][] arquivos = [[], "PK lixo"u8.ToArray(), [0xD0, 0xCF, 0x11, 0xE0, 0xA1], [0x89, (byte)'P', (byte)'N', (byte)'G', 0, 0, 0]];

        Assert.All(arquivos, a => Assert.Throws<PlanilhaInvalidaException>(() => LeitorDePlanilha.Ler(a, 6)));
    }

    [Fact]
    public void Zip_que_explode_ao_descompactar_e_recusado()
    {
        using var memoria = new MemoryStream();
        using (var zip = new ZipArchive(memoria, ZipArchiveMode.Create, leaveOpen: true))
        using (var item = zip.CreateEntry("xl/workbook.xml").Open())
            for (var i = 0; i < 60; i++)
                item.Write(new byte[1024 * 1024]);

        var erro = Assert.Throws<PlanilhaInvalidaException>(() => LeitorDePlanilha.Ler(memoria.ToArray(), 6));
        Assert.Contains("grande demais", erro.Message);
    }

    [Fact]
    public void Avisa_quando_passa_do_limite_de_linhas()
    {
        var csv = string.Join('\n', Enumerable.Repeat("Ana;1-2-3-4-5-6", LeitorDePlanilha.MaximoDeLinhas + 1));

        Assert.True(Assert.Single(LeitorDePlanilha.Ler(Encoding.UTF8.GetBytes(csv), 6)).Excedeu);
    }

    private static byte[] Xlsx(params (string Nome, string Linhas)[] abas)
    {
        const string ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        const string rel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        const string pacote = "http://schemas.openxmlformats.org/package/2006/relationships";
        using var memoria = new MemoryStream();
        using (var zip = new ZipArchive(memoria, ZipArchiveMode.Create, leaveOpen: true))
        {
            void Gravar(string caminho, string xml)
            {
                using var escritor = new StreamWriter(zip.CreateEntry(caminho).Open());
                escritor.Write("<?xml version=\"1.0\" encoding=\"UTF-8\"?>" + xml);
            }

            var sheets = string.Concat(abas.Select((a, i) => $"<sheet name=\"{a.Nome}\" sheetId=\"{i + 1}\" r:id=\"rId{i + 1}\"/>"));
            var ligacoes = string.Concat(abas.Select((_, i) => $"<Relationship Id=\"rId{i + 1}\" Type=\"{rel}/worksheet\" Target=\"worksheets/sheet{i + 1}.xml\"/>"));
            Gravar("_rels/.rels", $"<Relationships xmlns=\"{pacote}\"><Relationship Id=\"rId1\" Type=\"{rel}/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>");
            Gravar("xl/workbook.xml", $"<workbook xmlns=\"{ns}\" xmlns:r=\"{rel}\"><sheets>{sheets}</sheets></workbook>");
            Gravar("xl/_rels/workbook.xml.rels", $"<Relationships xmlns=\"{pacote}\">{ligacoes}</Relationships>");
            for (var i = 0; i < abas.Length; i++)
                Gravar($"xl/worksheets/sheet{i + 1}.xml", $"<worksheet xmlns=\"{ns}\"><sheetData>{abas[i].Linhas}</sheetData></worksheet>");
        }
        return memoria.ToArray();
    }
}
