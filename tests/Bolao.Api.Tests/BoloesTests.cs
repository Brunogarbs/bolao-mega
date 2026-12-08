using System.Net;
using System.Net.Http.Json;

namespace Bolao.Api.Tests;

[Collection(ColecaoApi.Nome)]
public class BoloesTests(ApiFixture api)
{
    [Fact]
    public async Task Bolao_do_inicio_ao_rateio()
    {
        var grupo = await Cenarios.GrupoAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, grupo, dezenasPorJogo: 6, valorPorPessoa: 50m);
        var participacaoAna = await Cenarios.EntrarAsync(grupo.Dono, bolaoId);
        var participacaoBeto = await Cenarios.EntrarAsync(grupo.Membro, bolaoId);

        await Cenarios.JogarAsync(grupo.Dono, bolaoId, 4, 8, 15, 16, 23, 42);   // sena
        await Cenarios.JogarAsync(grupo.Membro, bolaoId, 4, 8, 15, 16, 1, 2);   // quadra
        await Cenarios.JogarAsync(grupo.Membro, bolaoId, 10, 11, 12, 13, 14, 17);

        // Pagamentos: só o organizador marca.
        foreach (var participacao in new[] { participacaoAna, participacaoBeto })
            await (await grupo.Dono.Http.PatchAsJsonAsync($"/pools/{bolaoId}/shares/{participacao}", new { pago = true })).Json(HttpStatusCode.OK);

        var resumo = await (await grupo.Membro.Http.GetAsync($"/pools/{bolaoId}")).Json(HttpStatusCode.OK);
        Assert.Equal(6m, resumo.GetProperty("precoPorJogo").GetDecimal());
        Assert.Equal(2, resumo.GetProperty("pagantes").GetInt32());
        Assert.Equal(100m, resumo.GetProperty("arrecadado").GetDecimal());
        Assert.Equal(16, resumo.GetProperty("jogosQueCabem").GetInt64());   // floor(100 / 6)
        Assert.Equal(4m, resumo.GetProperty("sobra").GetDecimal());
        Assert.Equal(3, resumo.GetProperty("jogosCadastrados").GetInt32());
        Assert.Equal(participacaoBeto, resumo.Id("minhaParticipacaoId"));
        Assert.Equal("Membro", resumo.GetProperty("meuPapel").GetString());

        // Resultado e conferência.
        await (await grupo.Dono.Http.PutAsJsonAsync($"/pools/{bolaoId}/result", new { dezenas = new[] { 42, 23, 16, 15, 8, 4 } })).Json(HttpStatusCode.OK);
        var conferencia = await (await grupo.Membro.Http.GetAsync($"/pools/{bolaoId}/check")).Json(HttpStatusCode.OK);
        var jogos = conferencia.GetProperty("jogos").EnumerateArray().ToList();
        Assert.Equal([6, 4, 0], jogos.Select(j => j.GetProperty("acertos").GetInt32()));
        Assert.Equal("Dona Ana", jogos[0].GetProperty("autorNome").GetString());
        Assert.Equal([4, 8, 15, 16], jogos[1].GetProperty("dezenasAcertadas").Inteiros());
        Assert.Equal(1, conferencia.GetProperty("totais").GetProperty("senas").GetInt64());
        Assert.Equal(1, conferencia.GetProperty("totais").GetProperty("quadras").GetInt64());

        // Prêmio e rateio.
        Assert.Equal("premio_nao_informado", await (await grupo.Membro.Http.GetAsync($"/pools/{bolaoId}/split")).Codigo(HttpStatusCode.Conflict));
        await (await grupo.Dono.Http.PutAsJsonAsync($"/pools/{bolaoId}/prize", new { valor = 1000.01m })).Json(HttpStatusCode.NoContent);

        var rateio = await (await grupo.Membro.Http.GetAsync($"/pools/{bolaoId}/split")).Json(HttpStatusCode.OK);
        Assert.Equal(500m, rateio.GetProperty("valorPorPessoa").GetDecimal());
        Assert.Equal(0.01m, rateio.GetProperty("sobra").GetDecimal());
        Assert.Equal(2, rateio.GetProperty("partes").GetArrayLength());
        Assert.Contains("contador", rateio.GetProperty("aviso").GetString());

        await (await grupo.Dono.Http.PatchAsJsonAsync($"/pools/{bolaoId}/split/{participacaoBeto}", new { recebeu = true })).Json(HttpStatusCode.NoContent);
        rateio = await (await grupo.Membro.Http.GetAsync($"/pools/{bolaoId}/split")).Json(HttpStatusCode.OK);
        var parteBeto = rateio.GetProperty("partes").EnumerateArray().Single(p => p.Id("participacaoId") == participacaoBeto);
        Assert.Equal(JsonValueKindString, parteBeto.GetProperty("recebidoEm").ValueKind);
    }

    private const System.Text.Json.JsonValueKind JsonValueKindString = System.Text.Json.JsonValueKind.String;

    [Fact]
    public async Task Quem_nao_pagou_fica_fora_do_rateio()
    {
        var grupo = await Cenarios.GrupoAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, grupo);
        var participacaoAna = await Cenarios.EntrarAsync(grupo.Dono, bolaoId);
        var participacaoBeto = await Cenarios.EntrarAsync(grupo.Membro, bolaoId);
        await (await grupo.Dono.Http.PatchAsJsonAsync($"/pools/{bolaoId}/shares/{participacaoAna}", new { pago = true })).Json(HttpStatusCode.OK);
        await (await grupo.Dono.Http.PutAsJsonAsync($"/pools/{bolaoId}/prize", new { valor = 300m })).Json(HttpStatusCode.NoContent);

        var rateio = await (await grupo.Dono.Http.GetAsync($"/pools/{bolaoId}/split")).Json(HttpStatusCode.OK);

        Assert.Equal(300m, rateio.GetProperty("valorPorPessoa").GetDecimal());
        Assert.Equal(participacaoAna, Assert.Single(rateio.GetProperty("partes").EnumerateArray()).Id("participacaoId"));
        Assert.Equal(participacaoBeto, Assert.Single(rateio.GetProperty("naoPagantes").EnumerateArray()).Id("participacaoId"));

        // E quem não pagou não pode ser marcado como "recebeu".
        var recebeu = await grupo.Dono.Http.PatchAsJsonAsync($"/pools/{bolaoId}/split/{participacaoBeto}", new { recebeu = true });
        Assert.Equal("regra_de_negocio", await recebeu.Codigo(HttpStatusCode.UnprocessableEntity));
    }

    [Fact]
    public async Task Membro_comum_nao_marca_pagamento_nem_informa_premio()
    {
        var grupo = await Cenarios.GrupoAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, grupo);
        var participacaoBeto = await Cenarios.EntrarAsync(grupo.Membro, bolaoId);

        Assert.Equal(HttpStatusCode.Forbidden, (await grupo.Membro.Http.PatchAsJsonAsync($"/pools/{bolaoId}/shares/{participacaoBeto}", new { pago = true })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await grupo.Membro.Http.PutAsJsonAsync($"/pools/{bolaoId}/prize", new { valor = 10m })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await grupo.Membro.Http.PutAsJsonAsync($"/pools/{bolaoId}/result", new { dezenas = new[] { 1, 2, 3, 4, 5, 6 } })).StatusCode);
    }

    [Fact]
    public async Task Quem_nao_e_do_grupo_nao_ve_nem_entra_no_bolao()
    {
        var grupo = await Cenarios.GrupoAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, grupo);
        var estranho = await Usuarios.CriarAsync(api);

        Assert.Equal(HttpStatusCode.NotFound, (await estranho.Http.GetAsync($"/pools/{bolaoId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await estranho.Http.PostAsync($"/pools/{bolaoId}/shares", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await estranho.Http.GetAsync($"/pools/{bolaoId}/games")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await estranho.Http.GetAsync($"/pools/{bolaoId}/check")).StatusCode);
    }

    [Fact]
    public async Task Entrar_no_bolao_e_idempotente_e_fecha_no_prazo_de_pagamento()
    {
        var grupo = await Cenarios.GrupoAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, grupo);

        var primeira = await grupo.Membro.Http.PostAsync($"/pools/{bolaoId}/shares", null);
        var segunda = await grupo.Membro.Http.PostAsync($"/pools/{bolaoId}/shares", null);
        Assert.Equal((await primeira.Json(HttpStatusCode.Created)).Id(), (await segunda.Json(HttpStatusCode.OK)).Id());

        api.Relogio.Advance(TimeSpan.FromDays(9));

        Assert.Equal("prazo_encerrado", await (await grupo.Dono.Http.PostAsync($"/pools/{bolaoId}/shares", null)).Codigo(HttpStatusCode.UnprocessableEntity));
    }

    [Fact]
    public async Task Bolao_usa_o_preco_configurado_ou_o_informado()
    {
        var grupo = await Cenarios.GrupoAsync(api);
        var padrao = await Cenarios.BolaoAsync(api, grupo, dezenasPorJogo: 8);
        var agora = api.Relogio.GetUtcNow();
        var sobrescrito = await (await grupo.Dono.Http.PostAsJsonAsync($"/groups/{grupo.Id}/pools", new
        {
            nome = "Preço antigo", loteria = "MegaDaVirada", concurso = 2955, dezenasPorJogo = 7, valorPorPessoa = 100m,
            precoDaApostaSimples = 5m, prazoParaJogos = agora.AddDays(5), prazoParaPagamento = agora.AddDays(5),
        })).Json(HttpStatusCode.Created);

        Assert.Equal(168m, (await (await grupo.Dono.Http.GetAsync($"/pools/{padrao}")).Json(HttpStatusCode.OK)).GetProperty("precoPorJogo").GetDecimal());
        Assert.Equal(35m, (await (await grupo.Dono.Http.GetAsync($"/pools/{sobrescrito.Id()}")).Json(HttpStatusCode.OK)).GetProperty("precoPorJogo").GetDecimal());
    }

    [Fact]
    public async Task Bolao_invalido_e_recusado()
    {
        var grupo = await Cenarios.GrupoAsync(api);
        var agora = api.Relogio.GetUtcNow();

        var faltando = await grupo.Dono.Http.PostAsJsonAsync($"/groups/{grupo.Id}/pools", new { nome = "Sem nada" });
        var modalidade = await grupo.Dono.Http.PostAsJsonAsync($"/groups/{grupo.Id}/pools", new
        {
            nome = "21 dezenas", loteria = "MegaSena", concurso = 1, dezenasPorJogo = 21, valorPorPessoa = 50m,
            prazoParaJogos = agora.AddDays(1), prazoParaPagamento = agora.AddDays(1),
        });
        var prazoPassado = await grupo.Dono.Http.PostAsJsonAsync($"/groups/{grupo.Id}/pools", new
        {
            nome = "Atrasado", loteria = "MegaSena", concurso = 1, dezenasPorJogo = 6, valorPorPessoa = 50m,
            prazoParaJogos = agora.AddDays(-1), prazoParaPagamento = agora.AddDays(1),
        });

        Assert.True((await faltando.Json(HttpStatusCode.BadRequest)).GetProperty("errors").TryGetProperty("loteria", out _));
        Assert.Equal("regra_de_negocio", await modalidade.Codigo(HttpStatusCode.UnprocessableEntity));
        Assert.Equal("regra_de_negocio", await prazoPassado.Codigo(HttpStatusCode.UnprocessableEntity));
    }
}
