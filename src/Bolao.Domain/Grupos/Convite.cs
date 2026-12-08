using Bolao.Domain.Comum;

namespace Bolao.Domain.Grupos;

/// <summary>Link de convite para entrar no grupo. O código é gerado fora do domínio (aleatório, seguro).</summary>
public sealed class Convite : Entidade
{
    public const int TamanhoMaximoDoCodigo = 32;

    public Guid GrupoId { get; private init; }
    public string Codigo { get; private init; } = null!;
    public Guid CriadoPorId { get; private init; }
    public DateTimeOffset CriadoEm { get; private init; }
    public DateTimeOffset? ExpiraEm { get; private init; }
    public DateTimeOffset? RevogadoEm { get; private set; }

    private Convite() { }

    public Convite(Guid grupoId, string codigo, Guid criadoPorId, DateTimeOffset agora, DateTimeOffset? expiraEm = null)
    {
        if (string.IsNullOrWhiteSpace(codigo) || codigo.Length > TamanhoMaximoDoCodigo)
            throw new ArgumentException($"Código de convite deve ter entre 1 e {TamanhoMaximoDoCodigo} caracteres.", nameof(codigo));
        if (expiraEm <= agora)
            throw new RegraDeNegocioException("A expiração do convite deve ser no futuro.");

        GrupoId = grupoId;
        Codigo = codigo;
        CriadoPorId = criadoPorId;
        CriadoEm = agora;
        ExpiraEm = expiraEm;
    }

    public bool Valido(DateTimeOffset agora) => RevogadoEm is null && (ExpiraEm is null || agora < ExpiraEm);

    public void Revogar(DateTimeOffset agora) => RevogadoEm ??= agora;
}
