namespace Bolao.Infra.Persistencia;

/// <summary>
/// O conteúdo do bilhete, no próprio Postgres: a hospedagem gratuita não tem disco e assim ele some junto com o
/// bolão. Fica em tabela separada para listar os comprovantes sem carregar os arquivos.
/// </summary>
public sealed class ArquivoDoComprovante
{
    public Guid ComprovanteId { get; init; }
    public byte[] Conteudo { get; init; } = null!;
}
