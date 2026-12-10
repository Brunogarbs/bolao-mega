using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Bolao.Api.Tests;

/// <summary>Um usuário de teste com conta confirmada e um HttpClient já autenticado.</summary>
public sealed record UsuarioDeTeste(Guid Id, string Nome, string Login, string Email, string Senha, HttpClient Http);

public static partial class Usuarios
{
    public const string SenhaPadrao = "senha-forte-123";

    [GeneratedRegex(@"usuarioId=(?<id>[0-9a-fA-F-]{36})&token=(?<token>[A-Za-z0-9_-]+)")]
    private static partial Regex LinkComToken();

    public static (Guid UsuarioId, string Token) LerLink(string corpoDoEmail)
    {
        var m = LinkComToken().Match(corpoDoEmail);
        Assert.True(m.Success, "E-mail sem link com token: " + corpoDoEmail);
        return (Guid.Parse(m.Groups["id"].Value), m.Groups["token"].Value);
    }

    public static async Task<HttpResponseMessage> RegistrarAsync(HttpClient http, string nome, string login, string email, string senha = SenhaPadrao) =>
        await http.PostAsJsonAsync("/auth/register", new { nome, usuario = login, email, senha });

    public static async Task<UsuarioDeTeste> CriarAsync(ApiFixture api, string? nome = null)
    {
        var sufixo = Guid.NewGuid().ToString("N")[..10];
        nome ??= "Pessoa " + sufixo;
        var login = "u" + sufixo;
        var email = $"{login}@exemplo.com";
        var http = api.NovoCliente();

        var registro = await RegistrarAsync(http, nome, login, email);
        Assert.Equal(HttpStatusCode.Created, registro.StatusCode);

        var (usuarioId, token) = LerLink(api.Emails.Para(email).Last().Corpo);
        var confirmacao = await http.PostAsJsonAsync("/auth/confirm-email", new { usuarioId, token, senha = SenhaPadrao });
        Assert.Equal(HttpStatusCode.OK, confirmacao.StatusCode);

        var login_ = await http.PostAsJsonAsync("/auth/login", new { login, senha = SenhaPadrao });
        Assert.Equal(HttpStatusCode.OK, login_.StatusCode);
        var corpo = await login_.Content.ReadFromJsonAsync<JsonElement>();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", corpo.GetProperty("token").GetString());

        return new UsuarioDeTeste(usuarioId, nome, login, email, SenhaPadrao, http);
    }
}

public static class Http
{
    public static async Task<JsonElement> Json(this HttpResponseMessage resposta, HttpStatusCode esperado)
    {
        var texto = await resposta.Content.ReadAsStringAsync();
        Assert.True(resposta.StatusCode == esperado, $"Esperado {(int)esperado}, veio {(int)resposta.StatusCode}: {texto}");
        return texto.Length == 0 ? default : JsonDocument.Parse(texto).RootElement.Clone();
    }

    public static async Task<string> Codigo(this HttpResponseMessage resposta, HttpStatusCode esperado) =>
        (await resposta.Json(esperado)).GetProperty("codigo").GetString()!;

    public static Guid Id(this JsonElement json, string propriedade = "id") => json.GetProperty(propriedade).GetGuid();

    public static int[] Inteiros(this JsonElement json) => json.EnumerateArray().Select(e => e.GetInt32()).ToArray();

    public static string[] Textos(this JsonElement json) => json.EnumerateArray().Select(e => e.GetString()!).ToArray();
}
