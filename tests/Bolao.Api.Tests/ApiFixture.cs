using System.Collections.Concurrent;
using Bolao.Infra.Email;
using Bolao.Infra.Persistencia;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Testcontainers.PostgreSql;

namespace Bolao.Api.Tests;

/// <summary>
/// Api real (WebApplicationFactory) sobre um Postgres descartável. O relógio do domínio é falso e
/// pode ser adiantado para testar prazos; e-mails são capturados em memória (para ler os links com token).
/// </summary>
public sealed class ApiFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();

    /// <summary>Começa no "agora" real: os tokens JWT são validados com o relógio do sistema.</summary>
    public FakeTimeProvider Relogio { get; } = new(DateTimeOffset.UtcNow);
    public EmailsCapturados Emails { get; } = new();
    public WebApplicationFactory<Program> Fabrica { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        Fabrica = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.UseEnvironment("Testing");
            host.UseSetting("ConnectionStrings:Bolao", _postgres.GetConnectionString());
            host.UseSetting("Jwt:Chave", "chave-de-teste-com-mais-de-32-bytes-0123456789");
            host.UseSetting("LimiteDeRequisicoes:AutenticacaoPorMinuto", "100000");
            host.UseSetting("Email:SomenteLog", "true");
            host.UseSetting("App:UrlDoFront", "https://app.teste");
            host.ConfigureTestServices(services =>
            {
                services.AddSingleton<TimeProvider>(Relogio);
                services.AddSingleton<IEnviadorDeEmail>(Emails);
            });
        });

        using var escopo = Fabrica.Services.CreateScope();
        await escopo.ServiceProvider.GetRequiredService<BolaoDbContext>().Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await Fabrica.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    public HttpClient NovoCliente() => Fabrica.CreateClient();
}

public sealed class EmailsCapturados : IEnviadorDeEmail
{
    private readonly ConcurrentQueue<MensagemDeEmail> _mensagens = new();

    public Task EnviarAsync(MensagemDeEmail mensagem, CancellationToken cancellationToken = default)
    {
        _mensagens.Enqueue(mensagem);
        return Task.CompletedTask;
    }

    public IReadOnlyList<MensagemDeEmail> Para(string email) =>
        _mensagens.Where(m => string.Equals(m.Para, email, StringComparison.OrdinalIgnoreCase)).ToList();
}

[CollectionDefinition(Nome)]
public sealed class ColecaoApi : ICollectionFixture<ApiFixture>
{
    public const string Nome = "api";
}
