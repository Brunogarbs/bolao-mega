using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Bolao.Infra.Persistencia;

public static class MigracaoDoBanco
{
    /// <summary>
    /// Ligue (Banco__MigrarAoIniciar=true) só onde não dá para rodar "--migrar" antes de publicar, como no plano
    /// gratuito do Render. Se a migration falhar, a Api não sobe e a versão anterior continua no ar.
    /// </summary>
    public const string MigrarAoIniciar = "Banco:MigrarAoIniciar";

    public static async Task ExecutarAsync(IConfiguration configuration)
    {
        var conexao = configuration.GetConnectionString(BolaoDbContext.NomeDaConnectionString)
            ?? throw new InvalidOperationException($"ConnectionStrings:{BolaoDbContext.NomeDaConnectionString} não configurada.");
        var options = new DbContextOptionsBuilder<BolaoDbContext>();
        BolaoDbContext.Configurar(options, conexao);

        await using var db = new BolaoDbContext(options.Options);
        var pendentes = (await db.Database.GetPendingMigrationsAsync()).ToArray();
        if (pendentes.Length > 0)
            await db.Database.MigrateAsync();
        Console.WriteLine(pendentes.Length == 0 ? "Banco já atualizado." : $"Migrations aplicadas: {string.Join(", ", pendentes)}.");
    }
}
