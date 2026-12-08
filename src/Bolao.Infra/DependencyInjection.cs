using Bolao.Infra.Email;
using Bolao.Infra.Identidade;
using Bolao.Infra.Persistencia;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Bolao.Infra;

public static class DependencyInjection
{
    public static IServiceCollection AddInfra(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(BolaoDbContext.NomeDaConnectionString)
            ?? throw new InvalidOperationException(
                $"Connection string '{BolaoDbContext.NomeDaConnectionString}' não configurada (ConnectionStrings:{BolaoDbContext.NomeDaConnectionString}).");

        services.AddDbContext<BolaoDbContext>(options => BolaoDbContext.Configurar(options, connectionString));

        // Chaves no Postgres: tokens de e-mail/senha continuam válidos após reiniciar ou escalar a Api.
        services.AddDataProtection()
            .SetApplicationName("bolao-mega")
            .PersistKeysToDbContext<BolaoDbContext>();

        services
            .AddIdentityCore<Usuario>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.SignIn.RequireConfirmedEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequireUppercase = false;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            })
            .AddEntityFrameworkStores<BolaoDbContext>()
            .AddDefaultTokenProviders()
            .AddErrorDescriber<ErrosDoIdentityEmPortugues>();

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<IEnviadorDeEmail, EnviadorDeEmailNoLog>();

        return services;
    }
}
