using Bolao.Domain.Participacoes;

namespace Bolao.Tests.Comum;

public class EntidadeTests
{
    [Fact]
    public void Ids_sao_unicos_e_ordenaveis_no_tempo()
    {
        var agora = DateTimeOffset.UnixEpoch;
        var primeiro = new Participacao(Guid.Empty, Guid.Empty, agora);
        var segundo = new Participacao(Guid.Empty, Guid.Empty, agora);

        Assert.NotEqual(primeiro.Id, segundo.Id);
        Assert.Equal(7, primeiro.Id.Version);
    }
}
