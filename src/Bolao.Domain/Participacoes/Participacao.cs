using Bolao.Domain.Comum;

namespace Bolao.Domain.Participacoes;

/// <summary>
/// Quem entrou em qual bolão. Controla pagamento e recebimento do prêmio. Pode ser de uma conta ou só de um nome, de
/// quem o organizador cadastrou sem conta; nesse caso, um convite próprio passa a participação para a conta depois.
/// </summary>
public sealed class Participacao : Entidade
{
    public const int TamanhoMaximoDoNome = 60;

    public Guid BolaoId { get; private init; }

    /// <summary>Nulo enquanto a pessoa não tem conta.</summary>
    public Guid? UsuarioId { get; private set; }

    /// <summary>Nome de quem não tem conta; nulo quando há conta (o nome vem dela).</summary>
    public string? Nome { get; private set; }

    public DateTimeOffset EntrouEm { get; private init; }

    /// <summary>Quando o organizador marcou como pago. Nulo = não pagou.</summary>
    public DateTimeOffset? PagoEm { get; private set; }

    /// <summary>Quando o organizador marcou que a pessoa recebeu a parte do prêmio.</summary>
    public DateTimeOffset? PremioRecebidoEm { get; private set; }

    public bool Pagou => PagoEm is not null;
    public bool SemConta => UsuarioId is null;

    private Participacao() { }

    public Participacao(Guid bolaoId, Guid usuarioId, DateTimeOffset agora)
    {
        BolaoId = bolaoId;
        UsuarioId = usuarioId;
        EntrouEm = agora;
    }

    /// <summary>Pessoa cadastrada pelo organizador só com o nome, para poder registrar os jogos e o pagamento dela.</summary>
    public static Participacao SemContaComNome(Guid bolaoId, string nome, DateTimeOffset agora)
    {
        var limpo = string.Join(' ', (nome ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        if (limpo.Length == 0)
            throw new RegraDeNegocioException("Informe o nome da pessoa.");
        if (limpo.Length > TamanhoMaximoDoNome)
            throw new RegraDeNegocioException($"O nome deve ter no máximo {TamanhoMaximoDoNome} caracteres.");
        return new Participacao { BolaoId = bolaoId, Nome = limpo, EntrouEm = agora };
    }

    /// <summary>A pessoa criou a conta: jogos, pagamento e prêmio continuam, agora dela.</summary>
    public void VincularConta(Guid usuarioId)
    {
        if (!SemConta)
            throw new RegraDeNegocioException("Esta participação já é de uma conta.");
        UsuarioId = usuarioId;
        Nome = null;
    }

    public void MarcarPago(DateTimeOffset agora) => PagoEm ??= agora;

    public void DesmarcarPago()
    {
        if (PremioRecebidoEm is not null)
            throw new RegraDeNegocioException("Quem já recebeu o prêmio não pode ser marcado como não pago.");
        PagoEm = null;
    }

    public void MarcarPremioRecebido(DateTimeOffset agora)
    {
        if (!Pagou)
            throw new RegraDeNegocioException("Quem não pagou não entra no rateio.");
        PremioRecebidoEm ??= agora;
    }

    public void DesmarcarPremioRecebido() => PremioRecebidoEm = null;
}
