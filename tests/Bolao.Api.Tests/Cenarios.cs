using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Bolao.Api.Tests;

/// <summary>Um organizador (cria os bolões) e um amigo (entra em todos pelo convite).</summary>
public sealed record TurmaDeTeste(UsuarioDeTeste Dono, UsuarioDeTeste Membro);

public static class Cenarios
{
    private static int _concurso = 5_000;

    public static async Task<TurmaDeTeste> TurmaAsync(ApiFixture api)
    {
        var dono = await Usuarios.CriarAsync(api, "Dona Ana");
        var membro = await Usuarios.CriarAsync(api, "Beto");
        return new TurmaDeTeste(dono, membro);
    }

    /// <summary>
    /// O dono cria o bolão (sem participar) e o membro entra pelo convite, já participando.
    /// Prazos relativos ao relógio falso e concurso único por chamada, para não compartilhar resultado entre testes.
    /// </summary>
    public static async Task<Guid> BolaoAsync(ApiFixture api, TurmaDeTeste turma, int dezenasPorJogo = 6, decimal valorPorPessoa = 50m)
    {
        var agora = api.Relogio.GetUtcNow();
        var resposta = await turma.Dono.Http.PostAsJsonAsync($"/pools", new
        {
            nome = "Mega de teste",
            loteria = "MegaSena",
            concurso = Interlocked.Increment(ref _concurso),
            dezenasPorJogo,
            valorPorPessoa,
            prazoParaJogos = agora.AddDays(10),
            prazoParaPagamento = agora.AddDays(9),
        });
        var bolaoId = (await resposta.Json(HttpStatusCode.Created)).Id();
        await ConvidarAsync(turma.Dono, bolaoId, turma.Membro);
        return bolaoId;
    }

    /// <summary>Passa do prazo dos jogos do bolão de <see cref="BolaoAsync"/>: só então dá para digitar o resultado.</summary>
    public static void EncerrarJogos(ApiFixture api) => api.Relogio.Advance(TimeSpan.FromDays(11));

    public static async Task<JsonElement> ConvidarAsync(UsuarioDeTeste organizador, Guid bolaoId, UsuarioDeTeste convidado)
    {
        var convite = await (await organizador.Http.PostAsync($"/pools/{bolaoId}/invites", null)).Json(HttpStatusCode.Created);
        return await (await convidado.Http.PostAsync($"/invites/{convite.GetProperty("codigo").GetString()}/accept", null)).Json(HttpStatusCode.OK);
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
