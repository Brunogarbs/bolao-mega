using Bolao.Domain.Comum;

namespace Bolao.Domain.Grupos;

public enum SituacaoDoPedido
{
    Pendente,
    Aprovado,
    Recusado,
    /// <summary>A pessoa desistiu, ou entrou por um convite antes da resposta.</summary>
    Cancelado,
}

/// <summary>Quem achou o bolão na busca pede para entrar, e um organizador responde. Nunca entra sozinho.</summary>
public sealed class PedidoDeEntrada : Entidade
{
    /// <summary>Depois de um não, o tempo até poder pedir de novo ao mesmo bolão.</summary>
    public static readonly TimeSpan EsperaAposRecusa = TimeSpan.FromDays(7);

    public Guid GrupoId { get; private init; }
    public Guid UsuarioId { get; private init; }
    public DateTimeOffset PedidoEm { get; private init; }
    public SituacaoDoPedido Situacao { get; private set; }
    public DateTimeOffset? RespondidoEm { get; private set; }
    public Guid? RespondidoPorId { get; private set; }

    private PedidoDeEntrada() { }

    public PedidoDeEntrada(Guid grupoId, Guid usuarioId, DateTimeOffset agora)
    {
        GrupoId = grupoId;
        UsuarioId = usuarioId;
        PedidoEm = agora;
        Situacao = SituacaoDoPedido.Pendente;
    }

    public void Aprovar(Guid organizadorId, DateTimeOffset agora) => Responder(SituacaoDoPedido.Aprovado, organizadorId, agora);

    public void Recusar(Guid organizadorId, DateTimeOffset agora) => Responder(SituacaoDoPedido.Recusado, organizadorId, agora);

    public void Cancelar(DateTimeOffset agora) => Responder(SituacaoDoPedido.Cancelado, null, agora);

    /// <summary>Até quando esta recusa impede um novo pedido; nulo se não impede mais.</summary>
    public DateTimeOffset? ImpedeNovoPedidoAte(DateTimeOffset agora) =>
        Situacao == SituacaoDoPedido.Recusado && RespondidoEm + EsperaAposRecusa is { } fim && agora < fim ? fim : null;

    private void Responder(SituacaoDoPedido situacao, Guid? organizadorId, DateTimeOffset agora)
    {
        if (Situacao != SituacaoDoPedido.Pendente)
            throw new RegraDeNegocioException("Este pedido já foi respondido ou cancelado.");
        Situacao = situacao;
        RespondidoPorId = organizadorId;
        RespondidoEm = agora;
    }
}
