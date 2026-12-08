using Bolao.Infra.Identidade;
using Bolao.Infra.Persistencia;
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

        services
            .AddIdentityCore<Usuario>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.SignIn.RequireConfirmedEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireNonAlphanumeric = false;
            })
            .AddEntityFrameworkStores<BolaoDbContext>();

        services.TryAddSingleton(TimeProvider.System);

        return services;
    }
}
