using Bolao.Infra.Email;
using Bolao.Infra.Identidade;
using Bolao.Infra.Persistencia;
using Bolao.Infra.Resultados;
using Bolao.Infra.Site;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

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
                // Folgado, porque qualquer um pode errar a senha dos outros; quem testa senhas em massa para no limite por IP.
                options.Lockout.MaxFailedAccessAttempts = 10;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            })
            .AddEntityFrameworkStores<BolaoDbContext>()
            .AddDefaultTokenProviders()
            .AddErrorDescriber<ErrosDoIdentityEmPortugues>();

        services.TryAddSingleton(TimeProvider.System);
        services.AddEmail(configuration);
        services.AddConsultaDeResultados(configuration);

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
            services.AddSingleton<ITransporteDeEmail>(new TransportePeloSite(ConexaoComOSite.Criar(configuration, "Email:PeloSite")));
        else
            services.AddSingleton<ITransporteDeEmail, TransporteSmtp>();

        services.AddSingleton<FilaDeEmails>();
        services.AddHostedService(s => s.GetRequiredService<FilaDeEmails>());
        services.TryAddSingleton<IEnviadorDeEmail>(s => s.GetRequiredService<FilaDeEmails>());
    }

    private static void AddConsultaDeResultados(this IServiceCollection services, IConfiguration configuration)
    {
        // A Caixa pode recusar servidores de fora do Brasil: aí a consulta sai pelo site, que roda em São Paulo.
        var peloSite = configuration.GetValue<bool>("Resultados:PeloSite");
        var http = peloSite ? ConexaoComOSite.Criar(configuration, "Resultados:PeloSite") : ConsultaNaCaixa.CriarClienteDireto();
        if (peloSite)
            http.BaseAddress = new Uri(http.BaseAddress!, ConsultaNaCaixa.CaminhoNoSite);

        services.AddSingleton<IConsultaDeResultados>(s => new ConsultaComMemoria(
            new ConsultaComReserva(
                new ConsultaNaCaixa(http, s.GetRequiredService<ILogger<ConsultaNaCaixa>>()),
                new ConsultaNaLoteriasApi(
                    ConsultaNaCaixa.CriarClienteDireto(ConsultaNaLoteriasApi.Endereco), s.GetRequiredService<ILogger<ConsultaNaLoteriasApi>>())),
            s.GetRequiredService<TimeProvider>()));
    }
}
