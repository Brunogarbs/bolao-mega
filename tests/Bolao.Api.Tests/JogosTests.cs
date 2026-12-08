using System.Net;
using System.Net.Http.Json;

namespace Bolao.Api.Tests;

[Collection(ColecaoApi.Nome)]
public class JogosTests(ApiFixture api)
{
    [Fact]
    public async Task Jogo_valido_e_numerado_e_listado_para_todos()
    {
        var grupo = await Cenarios.GrupoAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, grupo);
        await Cenarios.EntrarAsync(grupo.Dono, bolaoId);
        await Cenarios.EntrarAsync(grupo.Membro, bolaoId);

        var primeiro = await Cenarios.JogarAsync(grupo.Dono, bolaoId, 60, 1, 30, 2, 45, 3);
        await Cenarios.JogarAsync(grupo.Membro, bolaoId, 7, 8, 9, 10, 11, 12);

        Assert.Equal(1, primeiro.GetProperty("numero").GetInt32());
        Assert.Equal([1, 2, 3, 30, 45, 60], primeiro.GetProperty("dezenas").Inteiros());
        Assert.Equal("01-02-03-30-45-60", primeiro.GetProperty("chave").GetString());

        var lista = await (await grupo.Membro.Http.GetAsync($"/pools/{bolaoId}/games")).Json(HttpStatusCode.OK);
        Assert.Equal([1, 2], lista.EnumerateArray().Select(j => j.GetProperty("numero").GetInt32()));
        Assert.Equal(["Dona Ana", "Beto"], lista.EnumerateArray().Select(j => j.GetProperty("autorNome").GetString()));
    }

    [Fact]
    public async Task Jogo_invalido_devolve_os_erros_do_dominio()
    {
        var grupo = await Cenarios.GrupoAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, grupo);
        await Cenarios.EntrarAsync(grupo.Membro, bolaoId);

        var resposta = await grupo.Membro.Http.PostAsJsonAsync($"/pools/{bolaoId}/games", new { dezenas = new[] { 0, 1, 1, 2, 3 } });

        var corpo = await resposta.Json(HttpStatusCode.UnprocessableEntity);
        Assert.Equal("jogo_invalido", corpo.GetProperty("codigo").GetString());
        Assert.Equal(["QuantidadeDeDezenasDiferenteDaModalidade", "DezenaForaDoIntervalo", "DezenaRepetida"], corpo.GetProperty("erros").Textos());
    }

    [Fact]
    public async Task Jogo_repetido_no_bolao_e_recusado_mesmo_de_outra_pessoa()
    {
        var grupo = await Cenarios.GrupoAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, grupo);
        await Cenarios.EntrarAsync(grupo.Dono, bolaoId);
        await Cenarios.EntrarAsync(grupo.Membro, bolaoId);
        await Cenarios.JogarAsync(grupo.Dono, bolaoId, 1, 2, 3, 4, 5, 6);

        var resposta = await grupo.Membro.Http.PostAsJsonAsync($"/pools/{bolaoId}/games", new { dezenas = new[] { 6, 5, 4, 3, 2, 1 } });

        Assert.Equal(["JogoRepetidoNoBolao"], (await resposta.Json(HttpStatusCode.UnprocessableEntity)).GetProperty("erros").Textos());
    }

    [Fact]
    public async Task Mesmo_jogo_em_outro_bolao_do_grupo_e_aceito()
    {
        var grupo = await Cenarios.GrupoAsync(api);
        var virada = await Cenarios.BolaoAsync(api, grupo);
        var marco = await Cenarios.BolaoAsync(api, grupo);
        await Cenarios.EntrarAsync(grupo.Dono, virada);
        await Cenarios.EntrarAsync(grupo.Dono, marco);

        await Cenarios.JogarAsync(grupo.Dono, virada, 1, 2, 3, 4, 5, 6);
        await Cenarios.JogarAsync(grupo.Dono, marco, 1, 2, 3, 4, 5, 6);
    }

    [Fact]
    public async Task Precisa_entrar_no_bolao_para_jogar()
    {
        var grupo = await Cenarios.GrupoAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, grupo);

        var resposta = await grupo.Membro.Http.PostAsJsonAsync($"/pools/{bolaoId}/games", new { dezenas = new[] { 1, 2, 3, 4, 5, 6 } });

        Assert.Equal("participacao_necessaria", await resposta.Codigo(HttpStatusCode.UnprocessableEntity));
    }

    [Fact]
    public async Task So_o_autor_ou_o_organizador_alteram_e_removem()
    {
        var grupo = await Cenarios.GrupoAsync(api);
        var outro = await Usuarios.CriarAsync(api, "Caio");
        var convite = await (await grupo.Dono.Http.PostAsync($"/groups/{grupo.Id}/invites", null)).Json(HttpStatusCode.Created);
        await (await outro.Http.PostAsync($"/invites/{convite.GetProperty("codigo").GetString()}/accept", null)).Json(HttpStatusCode.OK);

        var bolaoId = await Cenarios.BolaoAsync(api, grupo);
        await Cenarios.EntrarAsync(grupo.Membro, bolaoId);
        await Cenarios.EntrarAsync(outro, bolaoId);
        var jogo = (await Cenarios.JogarAsync(grupo.Membro, bolaoId, 1, 2, 3, 4, 5, 6)).Id();

        var porOutro = await outro.Http.PutAsJsonAsync($"/pools/{bolaoId}/games/{jogo}", new { dezenas = new[] { 7, 8, 9, 10, 11, 12 } });
        Assert.Equal("sem_permissao", await porOutro.Codigo(HttpStatusCode.Forbidden));
        Assert.Equal(HttpStatusCode.Forbidden, (await outro.Http.DeleteAsync($"/pools/{bolaoId}/games/{jogo}")).StatusCode);

        var peloAutor = await (await grupo.Membro.Http.PutAsJsonAsync($"/pools/{bolaoId}/games/{jogo}", new { dezenas = new[] { 7, 8, 9, 10, 11, 12 } })).Json(HttpStatusCode.OK);
        Assert.Equal("07-08-09-10-11-12", peloAutor.GetProperty("chave").GetString());

        // Alterar para as mesmas dezenas que ele já tem não é "repetido".
        await (await grupo.Membro.Http.PutAsJsonAsync($"/pools/{bolaoId}/games/{jogo}", new { dezenas = new[] { 12, 11, 10, 9, 8, 7 } })).Json(HttpStatusCode.OK);

        await (await grupo.Dono.Http.DeleteAsync($"/pools/{bolaoId}/games/{jogo}")).Json(HttpStatusCode.NoContent);
        Assert.Empty((await (await grupo.Dono.Http.GetAsync($"/pools/{bolaoId}/games")).Json(HttpStatusCode.OK)).EnumerateArray());
    }

    [Fact]
    public async Task Depois_do_prazo_nao_se_cria_altera_nem_remove_jogo()
    {
        var grupo = await Cenarios.GrupoAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, grupo);
        await Cenarios.EntrarAsync(grupo.Membro, bolaoId);
        var jogo = (await Cenarios.JogarAsync(grupo.Membro, bolaoId, 1, 2, 3, 4, 5, 6)).Id();

        api.Relogio.Advance(TimeSpan.FromDays(10));

        var criar = await grupo.Membro.Http.PostAsJsonAsync($"/pools/{bolaoId}/games", new { dezenas = new[] { 7, 8, 9, 10, 11, 12 } });
        var alterar = await grupo.Membro.Http.PutAsJsonAsync($"/pools/{bolaoId}/games/{jogo}", new { dezenas = new[] { 7, 8, 9, 10, 11, 12 } });
        var remover = await grupo.Dono.Http.DeleteAsync($"/pools/{bolaoId}/games/{jogo}");

        Assert.Equal(["PrazoEncerrado"], (await criar.Json(HttpStatusCode.UnprocessableEntity)).GetProperty("erros").Textos());
        Assert.Equal(["PrazoEncerrado"], (await alterar.Json(HttpStatusCode.UnprocessableEntity)).GetProperty("erros").Textos());
        Assert.Equal(["PrazoEncerrado"], (await remover.Json(HttpStatusCode.UnprocessableEntity)).GetProperty("erros").Textos());
    }

    [Fact]
    public async Task Importar_copia_meus_jogos_marca_ajuste_e_ignora_repetidos()
    {
        var grupo = await Cenarios.GrupoAsync(api);
        var anterior = await Cenarios.BolaoAsync(api, grupo, dezenasPorJogo: 6);
        await Cenarios.EntrarAsync(grupo.Membro, anterior);
        await Cenarios.EntrarAsync(grupo.Dono, anterior);
        var jogoA = (await Cenarios.JogarAsync(grupo.Membro, anterior, 1, 2, 3, 4, 5, 6)).Id();
        var jogoB = (await Cenarios.JogarAsync(grupo.Membro, anterior, 7, 8, 9, 10, 11, 12)).Id();
        var jogoDoDono = (await Cenarios.JogarAsync(grupo.Dono, anterior, 13, 14, 15, 16, 17, 18)).Id();

        // Outro grupo do mesmo usuário, com modalidade de 7 dezenas.
        var outroGrupo = (await (await grupo.Membro.Http.PostAsJsonAsync("/groups", new { nome = "Trabalho" })).Json(HttpStatusCode.Created)).Id();
        var agora = api.Relogio.GetUtcNow();
        var novo = (await (await grupo.Membro.Http.PostAsJsonAsync($"/groups/{outroGrupo}/pools", new
        {
            nome = "Sete dezenas", loteria = "MegaSena", concurso = 9_999, dezenasPorJogo = 7, valorPorPessoa = 50m,
            prazoParaJogos = agora.AddDays(3), prazoParaPagamento = agora.AddDays(3),
        })).Json(HttpStatusCode.Created)).Id();
        await Cenarios.EntrarAsync(grupo.Membro, novo);

        var meus = await (await grupo.Membro.Http.GetAsync($"/me/games?excludePool={novo}")).Json(HttpStatusCode.OK);
        Assert.Equal(2, meus.GetArrayLength());
        Assert.All(meus.EnumerateArray(), j => Assert.Equal("Família", j.GetProperty("grupoNome").GetString()));

        var importacao = await (await grupo.Membro.Http.PostAsJsonAsync($"/pools/{novo}/games/import",
            new { jogoIds = new[] { jogoA, jogoA, jogoDoDono, jogoB } })).Json(HttpStatusCode.OK);
        var situacoes = importacao.EnumerateArray().ToDictionary(i => i.Id("jogoId"), i => i.GetProperty("situacao").GetString());
        Assert.Equal("precisa_de_ajuste", situacoes[jogoA]);
        Assert.Equal("precisa_de_ajuste", situacoes[jogoB]);
        Assert.Equal("nao_encontrado", situacoes[jogoDoDono]);   // jogo de outra pessoa não se importa

        // Importar de novo: tudo repetido.
        var deNovo = await (await grupo.Membro.Http.PostAsJsonAsync($"/pools/{novo}/games/import",
            new { jogoIds = new[] { jogoA } })).Json(HttpStatusCode.OK);
        Assert.Equal("repetido", Assert.Single(deNovo.EnumerateArray()).GetProperty("situacao").GetString());

        // O jogo para ajuste é corrigido com a quantidade certa e deixa de precisar de ajuste.
        var copia = (await (await grupo.Membro.Http.GetAsync($"/pools/{novo}/games")).Json(HttpStatusCode.OK)).EnumerateArray().First();
        Assert.True(copia.GetProperty("precisaDeAjuste").GetBoolean());
        Assert.Equal(copia.GetProperty("copiadoDeJogoId").GetGuid(), jogoA);
        var corrigido = await (await grupo.Membro.Http.PutAsJsonAsync($"/pools/{novo}/games/{copia.Id()}",
            new { dezenas = new[] { 1, 2, 3, 4, 5, 6, 7 } })).Json(HttpStatusCode.OK);
        Assert.False(corrigido.GetProperty("precisaDeAjuste").GetBoolean());

        var resumo = await (await grupo.Membro.Http.GetAsync($"/pools/{novo}")).Json(HttpStatusCode.OK);
        Assert.Equal(1, resumo.GetProperty("jogosCadastrados").GetInt32());
        Assert.Equal(1, resumo.GetProperty("jogosParaAjuste").GetInt32());
    }
}
