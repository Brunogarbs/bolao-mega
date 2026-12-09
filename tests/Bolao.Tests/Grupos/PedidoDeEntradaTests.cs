using Bolao.Domain.Comum;
using Bolao.Domain.Grupos;

namespace Bolao.Tests.Grupos;

public class PedidoDeEntradaTests
{
    private static readonly DateTimeOffset Agora = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid Organizador = Guid.NewGuid();

    private static PedidoDeEntrada Criar() => new(Guid.NewGuid(), Guid.NewGuid(), Agora);

    [Fact]
    public void Aprovar_guarda_quem_respondeu_e_quando()
    {
        var pedido = Criar();

        pedido.Aprovar(Organizador, Agora.AddHours(1));

        Assert.Equal((SituacaoDoPedido.Aprovado, Organizador, Agora.AddHours(1)), (pedido.Situacao, pedido.RespondidoPorId!.Value, pedido.RespondidoEm!.Value));
    }

    [Fact]
    public void Pedido_respondido_nao_muda_mais()
    {
        var pedido = Criar();
        pedido.Cancelar(Agora);

        Assert.Throws<RegraDeNegocioException>(() => pedido.Aprovar(Organizador, Agora));
        Assert.Throws<RegraDeNegocioException>(() => pedido.Recusar(Organizador, Agora));
        Assert.Throws<RegraDeNegocioException>(() => pedido.Cancelar(Agora));
    }

    [Fact]
    public void Recusa_impede_novo_pedido_por_sete_dias()
    {
        var pedido = Criar();
        Assert.Null(pedido.ImpedeNovoPedidoAte(Agora));

        pedido.Recusar(Organizador, Agora);

        Assert.Equal(Agora.AddDays(7), pedido.ImpedeNovoPedidoAte(Agora.AddDays(7).AddTicks(-1)));
        Assert.Null(pedido.ImpedeNovoPedidoAte(Agora.AddDays(7)));
    }
}
