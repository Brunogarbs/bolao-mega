using System.Globalization;
using System.IO.Compression;
using System.Text;
using Bolao.Domain.Importacao;
using ExcelDataReader;

namespace Bolao.Infra.Planilhas;

/// <summary>O arquivo enviado não pode ser lido. A mensagem é para o usuário.</summary>
public sealed class PlanilhaInvalidaException(string mensagem, Exception? causa = null) : Exception(mensagem, causa);

/// <summary>Lê .xlsx e .csv como texto. O tipo é decidido pelo conteúdo, não pela extensão.</summary>
public static class LeitorDePlanilha
{
    public const int MaximoDeLinhas = 2_000;
    private const int MaximoDeColunas = 100;
    private const int MaximoDeAbas = 20;
    private const long MaximoDescompactado = 50 * 1024 * 1024;

    // Em ordem de preferência no empate: a vírgula por último, porque costuma separar as dezenas.
    private static readonly char[] Separadores = [';', '\t', '|', ','];

    /// <summary>Codificação do Excel em português.</summary>
    private static readonly Encoding Windows1252;

    // Construtor estático explícito, e não inicializador de campo: garante o registro antes de qualquer leitura.
    // O .NET só conhece a 1252 depois dele, e o ExcelDataReader a exige até para .xlsx.
    static LeitorDePlanilha()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        Windows1252 = Encoding.GetEncoding(1252);
    }

    /// <param name="dezenasPorJogo">Usado para escolher o separador do CSV: vale o que deixa mais jogos legíveis.</param>
    public static IReadOnlyList<Tabela> Ler(byte[] arquivo, int dezenasPorJogo)
    {
        if (arquivo.Length == 0)
            throw new PlanilhaInvalidaException("O arquivo está vazio.");
        if (arquivo.AsSpan().StartsWith("PK"u8))
            return LerXlsx(arquivo);
        // Assinatura do .xls antigo (e de .xlsx com senha).
        if (arquivo.AsSpan().StartsWith((ReadOnlySpan<byte>)[0xD0, 0xCF, 0x11, 0xE0]))
            throw new PlanilhaInvalidaException("Este formato não é aceito (.xls antigo ou planilha com senha). Salve como .xlsx ou .csv e envie de novo.");
        return [LerCsv(arquivo, dezenasPorJogo)];
    }

    private static Tabela LerCsv(byte[] arquivo, int dezenasPorJogo)
    {
        var texto = Decodificar(arquivo);
        if (texto.Contains('\0'))
            throw new PlanilhaInvalidaException("Não foi possível ler o arquivo. Envie um .xlsx ou .csv.");

        return Separadores
            .Select(separador =>
            {
                var linhas = LeitorDeCsv.Ler(texto, separador, MaximoDeLinhas + 1);
                return new Tabela("CSV", linhas.Take(MaximoDeLinhas).Select(l => l.Take(MaximoDeColunas).ToArray()).ToArray(), linhas.Count > MaximoDeLinhas);
            })
            .Select(tabela => (Tabela: tabela, Deteccao: DeteccaoDeColunas.Detectar(tabela, dezenasPorJogo)))
            .OrderByDescending(x => x.Deteccao.JogosCertos)
            .ThenByDescending(x => x.Deteccao.JogosLegiveis)
            // "Ana,1,2,3,4,5,6" também é legível como uma célula só; com mais colunas o nome fica separado.
            .ThenByDescending(x => x.Tabela.QuantidadeDeColunas)
            .First().Tabela;
    }

    /// <summary>UTF-8 (ou UTF-16 com BOM); se não for UTF-8 válido, é o "CSV" comum do Excel em português.</summary>
    private static string Decodificar(byte[] arquivo)
    {
        try
        {
            using var leitor = new StreamReader(new MemoryStream(arquivo), new UTF8Encoding(false, throwOnInvalidBytes: true), detectEncodingFromByteOrderMarks: true);
            return leitor.ReadToEnd();
        }
        catch (DecoderFallbackException)
        {
            return Windows1252.GetString(arquivo);
        }
    }

    private static List<Tabela> LerXlsx(byte[] arquivo)
    {
        try
        {
            GarantirTamanhoDescompactado(arquivo);

            using var leitor = ExcelReaderFactory.CreateOpenXmlReader(
                new MemoryStream(arquivo), new ExcelReaderConfiguration { FallbackEncoding = Windows1252 });
            var abas = new List<Tabela>();
            do
            {
                if (leitor.VisibleState == "visible")
                    abas.Add(LerAba(leitor));
            } while (abas.Count < MaximoDeAbas && leitor.NextResult());
            return abas.Count > 0 ? abas : throw new PlanilhaInvalidaException("A planilha não tem nenhuma aba visível.");
        }
        // A biblioteca lança tipos variados para arquivo corrompido (zip, xml, índice, formato...).
        catch (Exception ex) when (ex is not (PlanilhaInvalidaException or OutOfMemoryException))
        {
            throw new PlanilhaInvalidaException("Não foi possível ler a planilha. Abra no Excel, salve de novo como .xlsx ou .csv e tente outra vez.", ex);
        }
    }

    private static Tabela LerAba(IExcelDataReader leitor)
    {
        var linhas = new List<string[]>();
        var excedeu = false;
        while (leitor.Read())
        {
            var linha = Enumerable.Range(0, Math.Min(leitor.FieldCount, MaximoDeColunas)).Select(c => Texto(leitor.GetValue(c))).ToArray();
            if (linhas.Count < MaximoDeLinhas)
                linhas.Add(linha);
            else if (linha.Any(c => c.Length > 0))
            {
                excedeu = true;
                break;
            }
        }
        return new Tabela(leitor.Name, linhas, excedeu);
    }

    private static string Texto(object? valor) => valor switch
    {
        null => "",
        // Inteiro sem notação científica: um jogo escrito sem separador chega como 10203040506.
        double n when n == Math.Truncate(n) && Math.Abs(n) < 1e15 => n.ToString("0", CultureInfo.InvariantCulture),
        DateTime data => data.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => valor.ToString()?.Trim() ?? "",
    };

    /// <summary>Recusa "zip bomb" antes de entregar o arquivo à biblioteca, contando os bytes de verdade.</summary>
    private static void GarantirTamanhoDescompactado(byte[] arquivo)
    {
        using var zip = new ZipArchive(new MemoryStream(arquivo), ZipArchiveMode.Read);
        var buffer = new byte[81_920];
        long total = 0;
        foreach (var item in zip.Entries)
        {
            using var conteudo = item.Open();
            for (int lidos; (lidos = conteudo.Read(buffer)) > 0;)
                if ((total += lidos) > MaximoDescompactado)
                    throw new PlanilhaInvalidaException("A planilha é grande demais. Envie só a aba com os jogos.");
        }
    }
}
