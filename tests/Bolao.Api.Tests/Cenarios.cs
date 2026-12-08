using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Bolao.Api.Tests;

/// <summary>Grupo com organizador (dono) e um membro, e um bolão com prazos relativos ao relógio falso.</summary>
public sealed record GrupoDeTeste(Guid Id, UsuarioDeTeste Dono, UsuarioDeTeste Membro);

public static class Cenarios
{
    private static int _concurso = 5_000;

    public static async Task<GrupoDeTeste> GrupoAsync(ApiFixture api)
    {
        var dono = await Usuarios.CriarAsync(api, "Dona Ana");
        var membro = await Usuarios.CriarAsync(api, "Beto");

        var grupo = await (await dono.Http.PostAsJsonAsync("/groups", new { nome = "Família" })).Json(HttpStatusCode.Created);
        var convite = await (await dono.Http.PostAsync($"/groups/{grupo.Id()}/invites", null)).Json(HttpStatusCode.Created);
        await (await membro.Http.PostAsync($"/invites/{convite.GetProperty("codigo").GetString()}/accept", null)).Json(HttpStatusCode.OK);

        return new GrupoDeTeste(grupo.Id(), dono, membro);
    }

    /// <summary>Cria o bolão (concurso único por chamada, para não compartilhar resultado entre testes).</summary>
    public static async Task<Guid> BolaoAsync(ApiFixture api, GrupoDeTeste grupo, int dezenasPorJogo = 6, decimal valorPorPessoa = 50m)
    {
        var agora = api.Relogio.GetUtcNow();
        var resposta = await grupo.Dono.Http.PostAsJsonAsync($"/groups/{grupo.Id}/pools", new
        {
            nome = "Mega de teste",
            loteria = "MegaSena",
            concurso = Interlocked.Increment(ref _concurso),
            dezenasPorJogo,
            valorPorPessoa,
            prazoParaJogos = agora.AddDays(10),
            prazoParaPagamento = agora.AddDays(9),
        });
        return (await resposta.Json(HttpStatusCode.Created)).Id();
    }

    public static async Task<Guid> EntrarAsync(UsuarioDeTeste usuario, Guid bolaoId)
    {
        var resposta = await usuario.Http.PostAsync($"/pools/{bolaoId}/shares", null);
        Assert.True(resposta.StatusCode is HttpStatusCode.Created or HttpStatusCode.OK);
        return (await resposta.Content.ReadFromJsonAsync<JsonElement>()).Id();
    }

    public static async Task<JsonElement> JogarAsync(UsuarioDeTeste usuario, Guid bolaoId, params int[] dezenas) =>
        await (await usuario.Http.PostAsJsonAsync($"/pools/{bolaoId}/games", new { dezenas })).Json(HttpStatusCode.Created);
}
