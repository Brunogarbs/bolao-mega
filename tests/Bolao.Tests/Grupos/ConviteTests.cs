using Bolao.Domain.Comum;
using Bolao.Domain.Grupos;

namespace Bolao.Tests.Grupos;

public class ConviteTests
{
    private static readonly DateTimeOffset Agora = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Convite_sem_expiracao_vale_ate_ser_revogado()
    {
        var convite = new Convite(Guid.NewGuid(), "abc123", Guid.NewGuid(), Agora);

        Assert.True(convite.Valido(Agora.AddYears(1)));

        convite.Revogar(Agora.AddDays(1));

        Assert.False(convite.Valido(Agora.AddDays(2)));
    }

    [Fact]
    public void Convite_expira_no_horario_definido()
    {
        var convite = new Convite(Guid.NewGuid(), "abc123", Guid.NewGuid(), Agora, expiraEm: Agora.AddDays(7));

        Assert.True(convite.Valido(Agora.AddDays(7).AddSeconds(-1)));
        Assert.False(convite.Valido(Agora.AddDays(7)));
    }

    [Fact]
    public void Convite_por_email_guarda_para_quem_foi()
    {
        var convidado = Guid.NewGuid();

        var convite = Convite.PorEmail(Guid.NewGuid(), "abc123", Guid.NewGuid(), convidado, Agora, Agora.AddDays(7));

        Assert.Equal((convidado, true), (convite.ConvidadoId, convite.EnviadoPorEmail));
        Assert.False(new Convite(Guid.NewGuid(), "abc123", Guid.NewGuid(), Agora).EnviadoPorEmail);
    }

    [Fact]
    public void Expiracao_no_passado_lanca() =>
        Assert.Throws<RegraDeNegocioException>(() => new Convite(Guid.NewGuid(), "abc", Guid.NewGuid(), Agora, Agora));

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("123456789012345678901234567890123")]
    public void Codigo_invalido_lanca(string codigo) =>
        Assert.Throws<ArgumentException>(() => new Convite(Guid.NewGuid(), codigo, Guid.NewGuid(), Agora));
}
