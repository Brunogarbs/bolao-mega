using Bolao.Domain.Comum;

namespace Bolao.Domain.Comprovantes;

/// <summary>Foto ou PDF de um bilhete apostado. Aqui só os dados; o conteúdo é guardado à parte.</summary>
public sealed class Comprovante : Entidade
{
    /// <summary>O site, por onde o arquivo passa, não aceita mais de 4,5 MB por requisição.</summary>
    public const int TamanhoMaximoEmBytes = 4 * 1024 * 1024;
    public const int MaximoPorBolao = 20;
    public const long MaximoDeBytesPorBolao = 20 * 1024 * 1024;

    /// <summary>Somando todos os bolões: o banco gratuito é pequeno e criar bolão é livre.</summary>
    public const long MaximoDeBytesPorPessoa = 40 * 1024 * 1024;

    public const int TamanhoMaximoDoNome = 255;

    public Guid BolaoId { get; private init; }
    public string NomeDoArquivo { get; private init; } = null!;
    public string TipoDeConteudo { get; private init; } = null!;
    public long TamanhoEmBytes { get; private init; }
    public Guid EnviadoPorId { get; private init; }
    public DateTimeOffset EnviadoEm { get; private init; }

    /// <summary>Identifica o envio: o mesmo arquivo reenviado pela tela (internet ruim) não vira outro bilhete.</summary>
    public Guid? ChaveDeEnvio { get; private init; }

    private Comprovante() { }

    /// <param name="tipoDeConteudo">O que o conteúdo é de fato (<see cref="TipoDoArquivo.Detectar"/>), não o que o navegador disse.</param>
    public Comprovante(Guid bolaoId, string nomeDoArquivo, string? tipoDeConteudo, long tamanhoEmBytes, Guid enviadoPorId, DateTimeOffset agora, Guid? chaveDeEnvio = null)
    {
        if (string.IsNullOrWhiteSpace(nomeDoArquivo) || nomeDoArquivo.Length > TamanhoMaximoDoNome)
            throw new RegraDeNegocioException("Nome de arquivo inválido.");
        if (tipoDeConteudo is null || !TipoDoArquivo.Permitidos.Contains(tipoDeConteudo))
            throw new RegraDeNegocioException("O bilhete deve ser uma foto (JPEG, PNG ou WebP) ou um PDF.");
        if (tamanhoEmBytes <= 0 || tamanhoEmBytes > TamanhoMaximoEmBytes)
            throw new RegraDeNegocioException("O arquivo deve ter até 4 MB.");

        BolaoId = bolaoId;
        NomeDoArquivo = nomeDoArquivo;
        TipoDeConteudo = tipoDeConteudo;
        TamanhoEmBytes = tamanhoEmBytes;
        EnviadoPorId = enviadoPorId;
        EnviadoEm = agora;
        ChaveDeEnvio = chaveDeEnvio;
    }

    /// <summary>Quem enviou ou quem criou o bolão; outro admin não apaga a prova dos outros.</summary>
    public bool PodeSerExcluidoPor(Guid usuarioId, Guid criadorDoBolaoId) => usuarioId == EnviadoPorId || usuarioId == criadorDoBolaoId;

    /// <param name="bytesNoBolao">Já guardados, sem contar o novo.</param>
    /// <param name="maximoNoBolao">Bilhetes que este bolão guarda; o normal é <see cref="MaximoPorBolao"/>.</param>
    public static void GarantirEspaco(int quantidadeNoBolao, long bytesNoBolao, long bytesDaPessoa, long tamanhoDoNovo, int maximoNoBolao = MaximoPorBolao)
    {
        if (quantidadeNoBolao >= maximoNoBolao || bytesNoBolao + tamanhoDoNovo > MaximoDeBytesPorBolao)
            throw new RegraDeNegocioException($"Este bolão guarda até {maximoNoBolao} bilhetes, com 20 MB no total. Exclua algum para anexar outro.");
        if (bytesDaPessoa + tamanhoDoNovo > MaximoDeBytesPorPessoa)
            throw new RegraDeNegocioException("Você já guarda 40 MB de bilhetes nos seus bolões. Exclua os antigos para anexar outro.");
    }
}
