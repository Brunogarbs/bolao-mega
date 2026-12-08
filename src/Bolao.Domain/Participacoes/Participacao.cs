using Bolao.Domain.Comum;

namespace Bolao.Domain.Participacoes;

/// <summary>Quem entrou em qual bolão. Controla pagamento e recebimento do prêmio.</summary>
public sealed class Participacao : Entidade
{
    public Guid BolaoId { get; private init; }
    public Guid UsuarioId { get; private init; }
    public DateTimeOffset EntrouEm { get; private init; }

    /// <summary>Quando o organizador marcou como pago. Nulo = não pagou.</summary>
    public DateTimeOffset? PagoEm { get; private set; }

    /// <summary>Quando o organizador marcou que a pessoa recebeu a parte do prêmio.</summary>
    public DateTimeOffset? PremioRecebidoEm { get; private set; }

    public bool Pagou => PagoEm is not null;

    private Participacao() { }

    public Participacao(Guid bolaoId, Guid usuarioId, DateTimeOffset agora)
    {
        BolaoId = bolaoId;
        UsuarioId = usuarioId;
        EntrouEm = agora;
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
