using Bolao.Domain.Loterias;
using Microsoft.EntityFrameworkCore;

namespace Bolao.Infra.Tests;

[Collection(ColecaoPostgres.Nome)]
public class MigrationsTests(PostgresFixture banco)
{
    [Fact]
    public async Task Modelo_nao_tem_mudancas_sem_migration()
    {
        await using var contexto = banco.CriarContexto();

        Assert.False(contexto.Database.HasPendingModelChanges(),
            "O modelo mudou sem migration. Rode: dotnet ef migrations add <Nome> --project src/Bolao.Infra --output-dir Persistencia/Migrations");
        Assert.Empty(await contexto.Database.GetPendingMigrationsAsync());
    }

    [Fact]
    public async Task Precos_da_aposta_simples_vem_carregados()
    {
        await using var contexto = banco.CriarContexto();

        var precos = await contexto.PrecosDaAposta.AsNoTracking().ToDictionaryAsync(p => p.Loteria, p => p.PrecoDaApostaSimples);

        Assert.Equal(6.00m, precos[Loteria.MegaSena]);
        Assert.Equal(6.00m, precos[Loteria.MegaDaVirada]);
    }
}
