namespace Bolao.Domain.Comprovantes;

/// <summary>Reconhece o arquivo pelos primeiros bytes: o tipo e a extensão que o navegador informa podem mentir.</summary>
public static class TipoDoArquivo
{
    public const string Jpeg = "image/jpeg";
    public const string Png = "image/png";
    public const string WebP = "image/webp";
    public const string Pdf = "application/pdf";

    public static readonly IReadOnlySet<string> Permitidos = new HashSet<string> { Jpeg, Png, WebP, Pdf };

    public static string? Detectar(ReadOnlySpan<byte> conteudo) =>
        conteudo.StartsWith<byte>([0xFF, 0xD8, 0xFF]) ? Jpeg
        : conteudo.StartsWith<byte>([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]) ? Png
        : conteudo.Length >= 12 && conteudo.StartsWith("RIFF"u8) && conteudo[8..].StartsWith("WEBP"u8) ? WebP
        : conteudo.StartsWith("%PDF-"u8) ? Pdf
        : null;
}
