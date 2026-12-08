using Bolao.Domain.Comum;
using Bolao.Domain.Participacoes;

namespace Bolao.Tests.Participacoes;

public class ParticipacaoTests
{
    private static readonly DateTimeOffset Agora = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    private static Participacao Nova() => new(Guid.NewGuid(), Guid.NewGuid(), Agora);

    [Fact]
    public void Nova_participacao_nao_pagou()
    {
        var p = Nova();

        Assert.False(p.Pagou);
        Assert.Null(p.PremioRecebidoEm);
    }

    [Fact]
    public void Marcar_pago_guarda_a_primeira_data()
    {
        var p = Nova();

        p.MarcarPago(Agora.AddHours(1));
        p.MarcarPago(Agora.AddHours(2));

        Assert.True(p.Pagou);
        Assert.Equal(Agora.AddHours(1), p.PagoEm);
    }

    [Fact]
    public void Desmarcar_pago_volta_a_nao_pago()
    {
        var p = Nova();
        p.MarcarPago(Agora);

        p.DesmarcarPago();

        Assert.False(p.Pagou);
    }

    [Fact]
    public void Quem_nao_pagou_nao_pode_receber_premio() =>
        Assert.Throws<RegraDeNegocioException>(() => Nova().MarcarPremioRecebido(Agora));

    [Fact]
    public void Quem_recebeu_premio_nao_pode_ser_desmarcado_como_pago()
    {
        var p = Nova();
        p.MarcarPago(Agora);
        p.MarcarPremioRecebido(Agora.AddDays(30));

        Assert.Throws<RegraDeNegocioException>(p.DesmarcarPago);

        p.DesmarcarPremioRecebido();
        p.DesmarcarPago();
        Assert.False(p.Pagou);
    }
}
