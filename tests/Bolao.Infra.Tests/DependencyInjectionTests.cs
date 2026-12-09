using Bolao.Infra.Identidade;
using Bolao.Infra.Persistencia;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Bolao.Infra.Tests;

[Collection(ColecaoPostgres.Nome)]
public class DependencyInjectionTests(PostgresFixture banco)
{
    private ServiceProvider CriarServicos()
    {
        var configuracao = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Bolao"] = banco.ConnectionString,
                ["Email:SomenteLog"] = "true",
            })
            .Build();

        return new ServiceCollection().AddLogging().AddInfra(configuracao).BuildServiceProvider();
    }

    [Fact]
    public async Task AddInfra_registra_o_contexto_e_o_identity()
    {
        await using var servicos = CriarServicos();
        await using var escopo = servicos.CreateAsyncScope();
        var usuarios = escopo.ServiceProvider.GetRequiredService<UserManager<Usuario>>();
        var nome = "maria" + Guid.NewGuid().ToString("N")[..8];

        var criacao = await usuarios.CreateAsync(new Usuario { Nome = "Maria", UserName = nome, Email = nome + "@exemplo.com" }, "senhaForte123");

        Assert.True(criacao.Succeeded, string.Join("; ", criacao.Errors.Select(e => e.Description)));
        var salvo = await usuarios.FindByNameAsync(nome);
        Assert.NotNull(salvo);
        Assert.Equal("Maria", salvo.Nome);
        Assert.NotNull(escopo.ServiceProvider.GetRequiredService<BolaoDbContext>());
    }

    [Fact]
    public async Task Identity_recusa_email_repetido()
    {
        await using var servicos = CriarServicos();
        await using var escopo = servicos.CreateAsyncScope();
        var usuarios = escopo.ServiceProvider.GetRequiredService<UserManager<Usuario>>();
        var existente = await banco.CriarUsuarioAsync();

        var criacao = await usuarios.CreateAsync(
            new Usuario { Nome = "Outro", UserName = "x" + Guid.NewGuid().ToString("N")[..8], Email = existente.Email }, "senhaForte123");

        Assert.False(criacao.Succeeded);
        Assert.Contains(criacao.Errors, e => e.Code == "DuplicateEmail");
    }

    [Fact]
    public void AddInfra_sem_connection_string_falha_com_mensagem_clara()
    {
        var ex = Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AddInfra(new ConfigurationBuilder().Build()));

        Assert.Contains("ConnectionStrings:Bolao", ex.Message);
    }
}
