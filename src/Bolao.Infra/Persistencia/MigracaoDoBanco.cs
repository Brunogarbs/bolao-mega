using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Bolao.Infra.Persistencia;

public static class MigracaoDoBanco
{
    public static async Task ExecutarAsync(IConfiguration configuration)
    {
        var conexao = configuration.GetConnectionString(BolaoDbContext.NomeDaConnectionString)
            ?? throw new InvalidOperationException($"ConnectionStrings:{BolaoDbContext.NomeDaConnectionString} não configurada.");
        var options = new DbContextOptionsBuilder<BolaoDbContext>();
        BolaoDbContext.Configurar(options, conexao);

        await using var db = new BolaoDbContext(options.Options);
        var pendentes = (await db.Database.GetPendingMigrationsAsync()).ToArray();
        await db.Database.MigrateAsync();
        Console.WriteLine(pendentes.Length == 0 ? "Banco já atualizado." : $"Migrations aplicadas: {string.Join(", ", pendentes)}.");
    }
}
