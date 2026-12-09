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

        return new NpgsqlConnectionStringBuilder
        {
            Host = url.Host,
            Port = url.Port > 0 ? url.Port : NpgsqlConnection.DefaultPort,
            Database = Uri.UnescapeDataString(url.AbsolutePath.TrimStart('/')),
            Username = Uri.UnescapeDataString(usuario),
            Password = Uri.UnescapeDataString(senha),
        }.ConnectionString;
    }
}
