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

    /// <summary>Quem foi chamado pelo nome ou e-mail e já tem conta: vê o convite no app. Nulo no link aberto.</summary>
    public Guid? ConvidadoId { get; private init; }

    /// <summary>Saiu por e-mail: conta para o limite diário de quem convida.</summary>
    public bool EnviadoPorEmail { get; private init; }

    /// <summary>
    /// Convite de quem o organizador cadastrou sem conta: quem entra por ele fica com essa participação (jogos e
    /// pagamento). Vale uma vez.
    /// </summary>
    public Guid? ParticipacaoId { get; private init; }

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

    public static Convite PorEmail(
        Guid grupoId, string codigo, Guid criadoPorId, Guid? convidadoId, DateTimeOffset agora, DateTimeOffset expiraEm) =>
        new(grupoId, codigo, criadoPorId, agora, expiraEm) { ConvidadoId = convidadoId, EnviadoPorEmail = true };

    public static Convite ParaVincular(
        Guid grupoId, string codigo, Guid criadoPorId, Guid participacaoId, DateTimeOffset agora, DateTimeOffset expiraEm) =>
        new(grupoId, codigo, criadoPorId, agora, expiraEm) { ParticipacaoId = participacaoId };

    public bool Valido(DateTimeOffset agora) => RevogadoEm is null && (ExpiraEm is null || agora < ExpiraEm);

    public void Revogar(DateTimeOffset agora) => RevogadoEm ??= agora;
}
