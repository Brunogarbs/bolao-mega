using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Bolao.Infra.Persistencia;

/// <summary>
/// Usada só pelo <c>dotnet ef</c> (migrations), sem precisar subir a Api.
/// Lê <c>ConnectionStrings__Bolao</c> do ambiente; sem ela, usa o Postgres do docker-compose.
/// </summary>
internal sealed class BolaoDbContextFactory : IDesignTimeDbContextFactory<BolaoDbContext>
{
    private const string ConnectionStringDeDesenvolvimento =
        "Host=localhost;Port=5432;Database=bolao;Username=bolao;Password=bolao_dev";

    public BolaoDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable($"ConnectionStrings__{BolaoDbContext.NomeDaConnectionString}")
            ?? ConnectionStringDeDesenvolvimento;

        var options = new DbContextOptionsBuilder<BolaoDbContext>();
        BolaoDbContext.Configurar(options, connectionString);
        return new BolaoDbContext(options.Options);
    }
}
