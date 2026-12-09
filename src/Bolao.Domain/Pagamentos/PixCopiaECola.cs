using System.Globalization;
using System.Text;
using Bolao.Domain.Importacao;

namespace Bolao.Domain.Pagamentos;

/// <summary>
/// Código "copia e cola" do Pix (BR Code estático do Banco Central), o mesmo texto que vai no QR Code. Só leva a
/// chave e o valor: o dinheiro vai direto para quem recebe, sem passar pelo app.
/// </summary>
public static class PixCopiaECola
{
    private const int TamanhoMaximoDoRecebedor = 25;

    public static string Gerar(ChavePix chave, string recebedor, decimal valor)
    {
        Arrecadacao.GarantirValorPorPessoa(valor);
        var codigo = new StringBuilder()
            .Append(Campo("00", "01"))
            .Append(Campo("26", Campo("00", "br.gov.bcb.pix") + Campo("01", chave.Valor)))
            .Append(Campo("52", "0000"))
            .Append(Campo("53", "986")) // real
            .Append(Campo("54", valor.ToString("0.00", CultureInfo.InvariantCulture)))
            .Append(Campo("58", "BR"))
            .Append(Campo("59", NomeDoRecebedor(recebedor)))
            .Append(Campo("60", "BRASIL")) // cidade: obrigatória no formato, mas os bancos mostram a do cadastro da chave
            .Append(Campo("62", Campo("05", "***"))) // sem identificador
            .Append("6304")
            .ToString();
        return codigo + Crc16(codigo);
    }

    /// <summary>Sem acentos nem símbolos, em maiúsculas e no máximo 25 caracteres. Vazio se não sobra nada.</summary>
    public static string NomeDoRecebedor(string nome)
    {
        var limpo = string.Concat(BuscaDeNome.Normalizar(nome).Where(c => char.IsAsciiLetterOrDigit(c) || c == ' ')).ToUpperInvariant();
        return (limpo.Length > TamanhoMaximoDoRecebedor ? limpo[..TamanhoMaximoDoRecebedor] : limpo).Trim();
    }

    /// <summary>CRC-16/CCITT-FALSE, em quatro dígitos hexadecimais.</summary>
    public static string Crc16(string texto)
    {
        var crc = 0xFFFF;
        foreach (var b in Encoding.ASCII.GetBytes(texto))
        {
            crc ^= b << 8;
            for (var i = 0; i < 8; i++)
                crc = ((crc & 0x8000) != 0 ? (crc << 1) ^ 0x1021 : crc << 1) & 0xFFFF;
        }
        return crc.ToString("X4", CultureInfo.InvariantCulture);
    }

    private static string Campo(string id, string valor) => $"{id}{valor.Length:00}{valor}";
}
