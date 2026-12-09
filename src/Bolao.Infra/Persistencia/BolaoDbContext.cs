using Bolao.Domain.Boloes;
using Bolao.Domain.Comprovantes;
using Bolao.Domain.Grupos;
using Bolao.Domain.Jogos;
using Bolao.Domain.Loterias;
using Bolao.Domain.Participacoes;
using Bolao.Domain.Resultados;
using Bolao.Infra.Identidade;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Bolao.Infra.Persistencia;

public sealed class BolaoDbContext(DbContextOptions<BolaoDbContext> options)
    : IdentityDbContext<Usuario, IdentityRole<Guid>, Guid>(options), IDataProtectionKeyContext
{
    public const string NomeDaConnectionString = "Bolao";

    public DbSet<Grupo> Grupos => Set<Grupo>();
    public DbSet<MembroDoGrupo> MembrosDoGrupo => Set<MembroDoGrupo>();
    public DbSet<Convite> Convites => Set<Convite>();
    public DbSet<PedidoDeEntrada> PedidosDeEntrada => Set<PedidoDeEntrada>();
    public DbSet<BolaoDoGrupo> Boloes => Set<BolaoDoGrupo>();
    public DbSet<Participacao> Participacoes => Set<Participacao>();
    public DbSet<Jogo> Jogos => Set<Jogo>();
    public DbSet<Resultado> Resultados => Set<Resultado>();
    public DbSet<Comprovante> Comprovantes => Set<Comprovante>();
    public DbSet<ArquivoDoComprovante> ArquivosDosComprovantes => Set<ArquivoDoComprovante>();
    public DbSet<PrecoDaAposta> PrecosDaAposta => Set<PrecoDaAposta>();

    /// <summary>Chaves do Data Protection (tokens de confirmação de e-mail e redefinição de senha).</summary>
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    /// <summary>Configuração única do provider, usada pela DI e pela factory de design-time.</summary>
    public static void Configurar(DbContextOptionsBuilder options, string connectionString) =>
        options
            .UseNpgsql(ConexaoPostgres.Normalizar(connectionString), npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history"))
            .UseSnakeCaseNamingConvention();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Usuario>(usuario =>
        {
            usuario.ToTable("usuarios");
            usuario.Property(u => u.Nome).HasMaxLength(Usuario.TamanhoMaximoDoNome).IsRequired();
            usuario.HasIndex(u => u.NormalizedUserName).HasDatabaseName("ix_usuarios_normalized_user_name");
            usuario.HasIndex(u => u.NormalizedEmail).HasDatabaseName("ix_usuarios_normalized_email").IsUnique(); // e-mail único (escopo); Identity só garante isso na aplicação
        });

        // O Identity fixa nomes "AspNet*"; renomeia para snake_case como o resto do banco.
        builder.Entity<IdentityRole<Guid>>(papel =>
        {
            papel.ToTable("papeis");
            papel.HasIndex(r => r.NormalizedName).HasDatabaseName("ix_papeis_normalized_name");
        });
        builder.Entity<IdentityRoleClaim<Guid>>().ToTable("papel_claims");
        builder.Entity<IdentityUserRole<Guid>>().ToTable("usuario_papeis");
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("usuario_claims");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("usuario_logins");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("usuario_tokens");

        builder.ApplyConfigurationsFromAssembly(typeof(BolaoDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configuration)
    {
        // timestamptz no Npgsql só aceita offset zero: normaliza tudo para UTC ao gravar.
        configuration.Properties<DateTimeOffset>().HaveConversion<ParaUtc>();
        configuration.Properties<DateTimeOffset?>().HaveConversion<ParaUtc>();

        // Dinheiro: numeric(12,2) por padrão (até R$ 9.999.999.999,99).
        configuration.Properties<decimal>().HavePrecision(12, 2);
        configuration.Properties<decimal?>().HavePrecision(12, 2);
    }

    private sealed class ParaUtc() : ValueConverter<DateTimeOffset, DateTimeOffset>(
        valor => valor.ToUniversalTime(),
        valor => valor);
}
