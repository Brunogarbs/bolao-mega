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

    [Fact]
    public void Sem_conta_guarda_o_nome_limpo_e_paga_como_todos()
    {
        var p = Participacao.SemContaComNome(Guid.NewGuid(), "  Tia   Cida ", Agora);

        Assert.True(p.SemConta);
        Assert.Null(p.UsuarioId);
        Assert.Equal("Tia Cida", p.Nome);
        p.MarcarPago(Agora);
        Assert.True(p.Pagou);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Sem_conta_sem_nome_lanca(string nome) =>
        Assert.Throws<RegraDeNegocioException>(() => Participacao.SemContaComNome(Guid.NewGuid(), nome, Agora));

    [Fact]
    public void Sem_conta_com_nome_longo_lanca() =>
        Assert.Throws<RegraDeNegocioException>(() =>
            Participacao.SemContaComNome(Guid.NewGuid(), new string('a', Participacao.TamanhoMaximoDoNome + 1), Agora));

    [Fact]
    public void Vincular_conta_mantem_o_pagamento_e_tira_o_nome()
    {
        var p = Participacao.SemContaComNome(Guid.NewGuid(), "Cida", Agora);
        p.MarcarPago(Agora);
        var usuarioId = Guid.NewGuid();

        p.VincularConta(usuarioId);

        Assert.False(p.SemConta);
        Assert.Equal(usuarioId, p.UsuarioId);
        Assert.Null(p.Nome);
        Assert.True(p.Pagou);
        Assert.Throws<RegraDeNegocioException>(() => p.VincularConta(Guid.NewGuid()));
    }
}
