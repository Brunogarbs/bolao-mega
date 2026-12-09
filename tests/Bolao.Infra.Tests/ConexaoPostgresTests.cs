using Bolao.Infra.Persistencia;
using Npgsql;

namespace Bolao.Infra.Tests;

public class ConexaoPostgresTests
{
    [Theory]
    [InlineData("postgresql://bolao:s%40nha%3A1@dpg-abc:6432/bolao_db", 6432)]
    [InlineData("postgres://bolao:s%40nha%3A1@dpg-abc/bolao_db", 5432)]
    public void Converte_o_formato_de_url(string url, int porta)
    {
        var conexao = new NpgsqlConnectionStringBuilder(ConexaoPostgres.Normalizar(url));

        Assert.Equal(("dpg-abc", porta, "bolao_db"), (conexao.Host, conexao.Port, conexao.Database));
        Assert.Equal(("bolao", "s@nha:1"), (conexao.Username, conexao.Password));
    }

    [Fact]
    public void Formato_do_dotnet_passa_direto() => Assert.Equal("Host=x;Password=y", ConexaoPostgres.Normalizar("Host=x;Password=y"));

    [Fact]
    public void Url_invalida_falha_sem_mostrar_a_senha()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => ConexaoPostgres.Normalizar("postgres://segredo@host/banco"));
        Assert.DoesNotContain("segredo", ex.Message);
    }
}
