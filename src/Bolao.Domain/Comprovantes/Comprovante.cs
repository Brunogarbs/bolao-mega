using Bolao.Domain.Comum;

namespace Bolao.Domain.Comprovantes;

/// <summary>Foto ou PDF de um bilhete apostado. O arquivo fica no storage; aqui só os metadados.</summary>
public sealed class Comprovante : Entidade
{
    public const long TamanhoMaximoEmBytes = 10 * 1024 * 1024;
    public static readonly IReadOnlySet<string> TiposPermitidos =
        new HashSet<string> { "image/jpeg", "image/png", "image/webp", "image/heic", "application/pdf" };

    public Guid BolaoId { get; private init; }
    public string NomeDoArquivo { get; private init; } = null!;
    public string TipoDeConteudo { get; private init; } = null!;
    public long TamanhoEmBytes { get; private init; }

    /// <summary>Chave do objeto no storage (Blob/S3).</summary>
    public string CaminhoNoStorage { get; private init; } = null!;
    public Guid EnviadoPorId { get; private init; }
    public DateTimeOffset EnviadoEm { get; private init; }

    private Comprovante() { }

    public Comprovante(Guid bolaoId, string nomeDoArquivo, string tipoDeConteudo, long tamanhoEmBytes, string caminhoNoStorage, Guid enviadoPorId, DateTimeOffset agora)
    {
        if (string.IsNullOrWhiteSpace(nomeDoArquivo) || nomeDoArquivo.Length > 255)
            throw new RegraDeNegocioException("Nome de arquivo inválido.");
        if (!TiposPermitidos.Contains(tipoDeConteudo))
            throw new RegraDeNegocioException("O comprovante deve ser imagem (JPEG, PNG, WebP, HEIC) ou PDF.");
        if (tamanhoEmBytes <= 0 || tamanhoEmBytes > TamanhoMaximoEmBytes)
            throw new RegraDeNegocioException("O comprovante deve ter até 10 MB.");
        ArgumentException.ThrowIfNullOrWhiteSpace(caminhoNoStorage);

        BolaoId = bolaoId;
        NomeDoArquivo = nomeDoArquivo;
        TipoDeConteudo = tipoDeConteudo;
        TamanhoEmBytes = tamanhoEmBytes;
        CaminhoNoStorage = caminhoNoStorage;
        EnviadoPorId = enviadoPorId;
        EnviadoEm = agora;
    }
}
