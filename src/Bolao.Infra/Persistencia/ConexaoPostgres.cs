using Npgsql;

namespace Bolao.Infra.Persistencia;

public static class ConexaoPostgres
{
    /// <summary>
    /// Aceita também o formato URL (postgresql://usuario:senha@host:porta/banco), que o Render e outros provedores
    /// entregam e o Npgsql não entende. O formato do .NET passa direto.
    /// </summary>
    public static string Normalizar(string conexao)
    {
        if (!conexao.StartsWith("postgres://", StringComparison.Ordinal) && !conexao.StartsWith("postgresql://", StringComparison.Ordinal))
            return conexao;

        // A mensagem não inclui o valor, que tem a senha.
        if (!Uri.TryCreate(conexao, UriKind.Absolute, out var url) || url.UserInfo.Split(':', 2) is not [var usuario, var senha])
            throw new InvalidOperationException("Connection string do Postgres em formato de URL inválida.");

        var resultado = new NpgsqlConnectionStringBuilder
        {
            Host = url.Host,
            Port = url.Port > 0 ? url.Port : NpgsqlConnection.DefaultPort,
            Database = Uri.UnescapeDataString(url.AbsolutePath.TrimStart('/')),
            Username = Uri.UnescapeDataString(usuario),
            Password = Uri.UnescapeDataString(senha),
            // O Neon desliga com 5 minutos sem uso e derruba as conexões: melhor fechá-las antes.
            ConnectionIdleLifetime = 60,
        };
        foreach (var parametro in url.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
            Aplicar(resultado, Uri.UnescapeDataString(parametro).ToLowerInvariant());
        return resultado.ConnectionString;
    }

    private static void Aplicar(NpgsqlConnectionStringBuilder conexao, string parametro)
    {
        switch (parametro)
        {
            // "require" só criptografa, sem conferir com quem fala. O banco fica do outro lado da internet, então confere.
            case "sslmode=require" or "sslmode=verify-full":
                conexao.SslMode = SslMode.VerifyFull;
                break;
            case "channel_binding=require":
                conexao.ChannelBinding = ChannelBinding.Require;
                break;
            // Ignorar em silêncio poderia derrubar uma proteção que o provedor pediu.
            default:
                throw new InvalidOperationException($"Parâmetro não suportado na URL do Postgres: {parametro.Split('=')[0]}.");
        }
    }
}
