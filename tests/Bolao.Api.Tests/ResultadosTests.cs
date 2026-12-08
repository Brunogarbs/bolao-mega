using System.Net;
using System.Net.Http.Json;

namespace Bolao.Api.Tests;

[Collection(ColecaoApi.Nome)]
public class ResultadosTests(ApiFixture api)
{
    [Fact]
    public async Task Conferencia_sem_resultado_e_404()
    {
        var grupo = await Cenarios.GrupoAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, grupo);

        Assert.Equal("resultado_indisponivel", await (await grupo.Membro.Http.GetAsync($"/pools/{bolaoId}/check")).Codigo(HttpStatusCode.NotFound));
    }

    [Fact]
    public async Task Resultado_informado_fica_publico_por_concurso()
    {
        var grupo = await Cenarios.GrupoAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, grupo);
        var concurso = (await (await grupo.Dono.Http.GetAsync($"/pools/{bolaoId}")).Json(HttpStatusCode.OK)).GetProperty("concurso").GetInt32();

        await (await grupo.Dono.Http.PutAsJsonAsync($"/pools/{bolaoId}/result",
            new { dezenas = new[] { 60, 50, 40, 30, 20, 10 }, dataDoSorteio = "2027-01-10" })).Json(HttpStatusCode.OK);

        var publico = await (await api.NovoCliente().GetAsync($"/draws/megasena/{concurso}")).Json(HttpStatusCode.OK);
        Assert.Equal([10, 20, 30, 40, 50, 60], publico.GetProperty("dezenas").Inteiros());
        Assert.Equal("Manual", publico.GetProperty("fonte").GetString());
        Assert.Equal("2027-01-10", publico.GetProperty("dataDoSorteio").GetString());
    }

    [Fact]
    public async Task Organizador_de_outro_grupo_nao_troca_o_resultado_do_concurso()
    {
        var grupoA = await Cenarios.GrupoAsync(api);
        var grupoB = await Cenarios.GrupoAsync(api);
        var concurso = 77_777;
        var agora = api.Relogio.GetUtcNow();
        async Task<Guid> BolaoDoConcurso(GrupoDeTeste grupo) => (await (await grupo.Dono.Http.PostAsJsonAsync($"/groups/{grupo.Id}/pools", new
        {
            nome = "Mesmo concurso", loteria = "MegaSena", concurso, dezenasPorJogo = 6, valorPorPessoa = 10m,
            prazoParaJogos = agora.AddDays(2), prazoParaPagamento = agora.AddDays(2),
        })).Json(HttpStatusCode.Created)).Id();
        var bolaoA = await BolaoDoConcurso(grupoA);
        var bolaoB = await BolaoDoConcurso(grupoB);

        await (await grupoA.Dono.Http.PutAsJsonAsync($"/pools/{bolaoA}/result", new { dezenas = new[] { 1, 2, 3, 4, 5, 6 } })).Json(HttpStatusCode.OK);

        var diferente = await grupoB.Dono.Http.PutAsJsonAsync($"/pools/{bolaoB}/result", new { dezenas = new[] { 7, 8, 9, 10, 11, 12 } });
        Assert.Equal("regra_de_negocio", await diferente.Codigo(HttpStatusCode.UnprocessableEntity));

        // As mesmas dezenas só confirmam; e quem informou pode corrigir.
        await (await grupoB.Dono.Http.PutAsJsonAsync($"/pools/{bolaoB}/result", new { dezenas = new[] { 6, 5, 4, 3, 2, 1 } })).Json(HttpStatusCode.OK);
        await (await grupoA.Dono.Http.PutAsJsonAsync($"/pools/{bolaoA}/result", new { dezenas = new[] { 1, 2, 3, 4, 5, 7 } })).Json(HttpStatusCode.OK);

        var conferenciaB = await (await grupoB.Membro.Http.GetAsync($"/pools/{bolaoB}/check")).Json(HttpStatusCode.OK);
        Assert.Equal([1, 2, 3, 4, 5, 7], conferenciaB.GetProperty("resultado").GetProperty("dezenas").Inteiros());
    }

    [Fact]
    public async Task Resultado_invalido_e_recusado()
    {
        var grupo = await Cenarios.GrupoAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, grupo);

        var resposta = await grupo.Dono.Http.PutAsJsonAsync($"/pools/{bolaoId}/result", new { dezenas = new[] { 1, 2, 3, 4, 5 } });

        Assert.Equal("regra_de_negocio", await resposta.Codigo(HttpStatusCode.UnprocessableEntity));
    }

    [Fact]
    public async Task Jogos_para_ajuste_ficam_fora_da_conferencia()
    {
        var grupo = await Cenarios.GrupoAsync(api);
        var anterior = await Cenarios.BolaoAsync(api, grupo, dezenasPorJogo: 7);
        await Cenarios.EntrarAsync(grupo.Membro, anterior);
        var jogo7 = (await Cenarios.JogarAsync(grupo.Membro, anterior, 1, 2, 3, 4, 5, 6, 7)).Id();

        var bolaoId = await Cenarios.BolaoAsync(api, grupo, dezenasPorJogo: 6);
        await Cenarios.EntrarAsync(grupo.Membro, bolaoId);
        await Cenarios.JogarAsync(grupo.Membro, bolaoId, 10, 20, 30, 40, 50, 60);
        await (await grupo.Membro.Http.PostAsJsonAsync($"/pools/{bolaoId}/games/import", new { jogoIds = new[] { jogo7 } })).Json(HttpStatusCode.OK);
        await (await grupo.Dono.Http.PutAsJsonAsync($"/pools/{bolaoId}/result", new { dezenas = new[] { 1, 2, 3, 4, 5, 6 } })).Json(HttpStatusCode.OK);

        var conferencia = await (await grupo.Membro.Http.GetAsync($"/pools/{bolaoId}/check")).Json(HttpStatusCode.OK);

        Assert.Equal(0, Assert.Single(conferencia.GetProperty("jogos").EnumerateArray()).GetProperty("acertos").GetInt32());
        Assert.Equal(1, conferencia.GetProperty("jogosParaAjusteNaoConferidos").GetInt32());
    }

    [Fact]
    public async Task Loteria_desconhecida_em_draws_e_404()
    {
        Assert.Equal("nao_encontrado", await (await api.NovoCliente().GetAsync("/draws/lotofacil/1")).Codigo(HttpStatusCode.NotFound));
    }
}
