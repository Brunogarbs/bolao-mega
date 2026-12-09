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
        services.AddEmail(configuration);

        return services;
    }

    private static void AddEmail(this IServiceCollection services, IConfiguration configuration)
    {
        var secao = configuration.GetSection(OpcoesDeEmail.Secao);
        var opcoes = secao.Get<OpcoesDeEmail>() ?? new OpcoesDeEmail();
        // Sem e-mail ninguém confirma a conta: melhor a Api nem subir do que descobrir isso pelo usuário.
        if (opcoes.Problema() is { } problema)
            throw new InvalidOperationException(problema);

        services.Configure<OpcoesDeEmail>(secao);
        if (opcoes.SomenteLog)
            services.AddSingleton<ITransporteDeEmail, TransporteNoLog>();
        else if (opcoes.PeloSite)
            services.AddSingleton<ITransporteDeEmail>(CriarTransportePeloSite(configuration));
        else
            services.AddSingleton<ITransporteDeEmail, TransporteSmtp>();

        services.AddSingleton<FilaDeEmails>();
        services.AddHostedService(s => s.GetRequiredService<FilaDeEmails>());
        services.TryAddSingleton<IEnviadorDeEmail>(s => s.GetRequiredService<FilaDeEmails>());
    }

    private static TransportePeloSite CriarTransportePeloSite(IConfiguration configuration)
    {
        var segredo = configuration["App:SegredoDoFront"] ?? "";
        if (segredo.Length < TransportePeloSite.TamanhoMinimoDoSegredo)
            throw new InvalidOperationException($"Email:PeloSite exige App:SegredoDoFront com pelo menos {TransportePeloSite.TamanhoMinimoDoSegredo} caracteres.");
        if (!Uri.TryCreate(configuration["App:UrlDoFront"], UriKind.Absolute, out var site) || (site.Scheme != Uri.UriSchemeHttps && !site.IsLoopback))
            throw new InvalidOperationException("Email:PeloSite exige App:UrlDoFront com https.");
        return new TransportePeloSite(TransportePeloSite.CriarCliente(site), segredo);
    }
}
