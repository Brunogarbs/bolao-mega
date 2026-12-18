using System.Net;
using System.Net.Http.Json;

namespace Bolao.Api.Tests;

[Collection(ColecaoApi.Nome)]
public class JogosTests(ApiFixture api)
{
    [Fact]
    public async Task Jogo_valido_e_numerado_e_listado_para_todos()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        await Cenarios.EntrarAsync(turma.Dono, bolaoId);
        await Cenarios.EntrarAsync(turma.Membro, bolaoId);

        var primeiro = await Cenarios.JogarAsync(turma.Dono, bolaoId, 60, 1, 30, 2, 45, 3);
        await Cenarios.JogarAsync(turma.Membro, bolaoId, 7, 8, 9, 10, 11, 12);

        Assert.Equal(1, primeiro.GetProperty("numero").GetInt32());
        Assert.Equal([1, 2, 3, 30, 45, 60], primeiro.GetProperty("dezenas").Inteiros());
        Assert.Equal("01-02-03-30-45-60", primeiro.GetProperty("chave").GetString());

        var lista = await (await turma.Membro.Http.GetAsync($"/pools/{bolaoId}/games")).Json(HttpStatusCode.OK);
        Assert.Equal([1, 2], lista.EnumerateArray().Select(j => j.GetProperty("numero").GetInt32()));
        Assert.Equal(["Dona Ana", "Beto"], lista.EnumerateArray().Select(j => j.GetProperty("autorNome").GetString()));
    }

    [Fact]
    public async Task Jogo_invalido_devolve_os_erros_do_dominio()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        await Cenarios.EntrarAsync(turma.Membro, bolaoId);

        var resposta = await turma.Membro.Http.PostAsJsonAsync($"/pools/{bolaoId}/games", new { dezenas = new[] { 0, 1, 1, 2, 3 } });

        var corpo = await resposta.Json(HttpStatusCode.UnprocessableEntity);
        Assert.Equal("jogo_invalido", corpo.GetProperty("codigo").GetString());
        Assert.Equal(["QuantidadeDeDezenasDiferenteDaModalidade", "DezenaForaDoIntervalo", "DezenaRepetida"], corpo.GetProperty("erros").Textos());
    }

    [Fact]
    public async Task Jogo_repetido_no_bolao_e_recusado_mesmo_de_outra_pessoa()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        await Cenarios.EntrarAsync(turma.Dono, bolaoId);
        await Cenarios.EntrarAsync(turma.Membro, bolaoId);
        await Cenarios.JogarAsync(turma.Dono, bolaoId, 1, 2, 3, 4, 5, 6);

        var resposta = await turma.Membro.Http.PostAsJsonAsync($"/pools/{bolaoId}/games", new { dezenas = new[] { 6, 5, 4, 3, 2, 1 } });

        Assert.Equal(["JogoRepetidoNoBolao"], (await resposta.Json(HttpStatusCode.UnprocessableEntity)).GetProperty("erros").Textos());
    }

    [Fact]
    public async Task Mesmo_jogo_em_outro_bolao_e_aceito()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var virada = await Cenarios.BolaoAsync(api, turma);
        var marco = await Cenarios.BolaoAsync(api, turma);
        await Cenarios.EntrarAsync(turma.Dono, virada);
        await Cenarios.EntrarAsync(turma.Dono, marco);

        await Cenarios.JogarAsync(turma.Dono, virada, 1, 2, 3, 4, 5, 6);
        await Cenarios.JogarAsync(turma.Dono, marco, 1, 2, 3, 4, 5, 6);
    }

    [Fact]
    public async Task Precisa_entrar_no_bolao_para_jogar()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);

        var resposta = await turma.Dono.Http.PostAsJsonAsync($"/pools/{bolaoId}/games", new { dezenas = new[] { 1, 2, 3, 4, 5, 6 } });

        Assert.Equal("participacao_necessaria", await resposta.Codigo(HttpStatusCode.UnprocessableEntity));
    }

    [Fact]
    public async Task So_o_autor_ou_o_organizador_alteram_e_removem()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var outro = await Usuarios.CriarAsync(api, "Caio");
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        await Cenarios.ConvidarAsync(turma.Dono, bolaoId, outro);
        var jogo = (await Cenarios.JogarAsync(turma.Membro, bolaoId, 1, 2, 3, 4, 5, 6)).Id();

        var porOutro = await outro.Http.PutAsJsonAsync($"/pools/{bolaoId}/games/{jogo}", new { dezenas = new[] { 7, 8, 9, 10, 11, 12 } });
        Assert.Equal("sem_permissao", await porOutro.Codigo(HttpStatusCode.Forbidden));
        Assert.Equal(HttpStatusCode.Forbidden, (await outro.Http.DeleteAsync($"/pools/{bolaoId}/games/{jogo}")).StatusCode);

        var peloAutor = await (await turma.Membro.Http.PutAsJsonAsync($"/pools/{bolaoId}/games/{jogo}", new { dezenas = new[] { 7, 8, 9, 10, 11, 12 } })).Json(HttpStatusCode.OK);
        Assert.Equal("07-08-09-10-11-12", peloAutor.GetProperty("chave").GetString());

        // Alterar para as mesmas dezenas que ele já tem não é "repetido".
        await (await turma.Membro.Http.PutAsJsonAsync($"/pools/{bolaoId}/games/{jogo}", new { dezenas = new[] { 12, 11, 10, 9, 8, 7 } })).Json(HttpStatusCode.OK);

        await (await turma.Dono.Http.DeleteAsync($"/pools/{bolaoId}/games/{jogo}")).Json(HttpStatusCode.NoContent);
        Assert.Empty((await (await turma.Dono.Http.GetAsync($"/pools/{bolaoId}/games")).Json(HttpStatusCode.OK)).EnumerateArray());
    }

    [Fact]
    public async Task Depois_do_prazo_nao_se_cria_altera_nem_remove_jogo()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        await Cenarios.EntrarAsync(turma.Membro, bolaoId);
        var jogo = (await Cenarios.JogarAsync(turma.Membro, bolaoId, 1, 2, 3, 4, 5, 6)).Id();

        api.Relogio.Advance(TimeSpan.FromDays(10));

        var criar = await turma.Membro.Http.PostAsJsonAsync($"/pools/{bolaoId}/games", new { dezenas = new[] { 7, 8, 9, 10, 11, 12 } });
        var alterar = await turma.Membro.Http.PutAsJsonAsync($"/pools/{bolaoId}/games/{jogo}", new { dezenas = new[] { 7, 8, 9, 10, 11, 12 } });
        var remover = await turma.Dono.Http.DeleteAsync($"/pools/{bolaoId}/games/{jogo}");

        Assert.Equal(["PrazoEncerrado"], (await criar.Json(HttpStatusCode.UnprocessableEntity)).GetProperty("erros").Textos());
        Assert.Equal(["PrazoEncerrado"], (await alterar.Json(HttpStatusCode.UnprocessableEntity)).GetProperty("erros").Textos());
        Assert.Equal(["PrazoEncerrado"], (await remover.Json(HttpStatusCode.UnprocessableEntity)).GetProperty("erros").Textos());
    }

    [Fact]
    public async Task Importar_copia_meus_jogos_do_mesmo_tamanho_e_ignora_repetidos()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var anterior = await Cenarios.BolaoAsync(api, turma);
        await Cenarios.EntrarAsync(turma.Dono, anterior);
        var meu = (await Cenarios.JogarAsync(turma.Membro, anterior, 1, 2, 3, 4, 5, 6)).Id();
        var doDono = (await Cenarios.JogarAsync(turma.Dono, anterior, 13, 14, 15, 16, 17, 18)).Id();
        var deNove = await Cenarios.BolaoAsync(api, turma, dezenasPorJogo: 9);
        var jogoDeNove = (await Cenarios.JogarAsync(turma.Membro, deNove, 1, 2, 3, 4, 5, 6, 7, 8, 9)).Id();
        var novo = await Cenarios.BolaoAsync(api, turma);

        var meus = await (await turma.Membro.Http.GetAsync($"/me/games?excludePool={novo}")).Json(HttpStatusCode.OK);
        Assert.Equal(2, meus.GetArrayLength());

        async Task<Dictionary<Guid, string?>> Importar(params Guid[] jogoIds) =>
            (await (await turma.Membro.Http.PostAsJsonAsync($"/pools/{novo}/games/import", new { jogoIds })).Json(HttpStatusCode.OK))
                .EnumerateArray().ToDictionary(i => i.Id("jogoId"), i => i.GetProperty("situacao").GetString());

        var situacoes = await Importar(meu, meu, doDono, jogoDeNove);
        Assert.Equal("importado", situacoes[meu]);
        Assert.Equal("outro_tamanho", situacoes[jogoDeNove]);   // um bolão só tem jogos de um tamanho
        Assert.Equal("nao_encontrado", situacoes[doDono]);      // jogo de outra pessoa não se importa
        Assert.Equal("repetido", (await Importar(meu))[meu]);

        var copia = Assert.Single((await (await turma.Membro.Http.GetAsync($"/pools/{novo}/games")).Json(HttpStatusCode.OK)).EnumerateArray());
        Assert.Equal(meu, copia.Id("copiadoDeJogoId"));
        Assert.Equal(6, copia.GetProperty("dezenas").GetArrayLength());
    }

    [Fact]
    public async Task Jogo_de_outro_tamanho_e_recusado_ao_cadastrar_e_ao_alterar()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma, dezenasPorJogo: 6);
        var jogo = (await Cenarios.JogarAsync(turma.Membro, bolaoId, 1, 2, 3, 4, 5, 6)).Id();
        var deNove = new { dezenas = new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 } };

        var criar = await turma.Membro.Http.PostAsJsonAsync($"/pools/{bolaoId}/games", deNove);
        var alterar = await turma.Membro.Http.PutAsJsonAsync($"/pools/{bolaoId}/games/{jogo}", deNove);

        Assert.Equal(["QuantidadeDeDezenasDiferenteDaModalidade"], (await criar.Json(HttpStatusCode.UnprocessableEntity)).GetProperty("erros").Textos());
        Assert.Equal(["QuantidadeDeDezenasDiferenteDaModalidade"], (await alterar.Json(HttpStatusCode.UnprocessableEntity)).GetProperty("erros").Textos());
    }

    private static Task<HttpResponseMessage> MarcarAsync(UsuarioDeTeste quem, Guid bolaoId, bool apostado, params Guid[] jogoIds) =>
        quem.Http.PutAsJsonAsync($"/pools/{bolaoId}/games/played", new { jogoIds, apostado });

    private static async Task<Dictionary<Guid, bool>> ApostadosAsync(UsuarioDeTeste quem, Guid bolaoId) =>
        (await (await quem.Http.GetAsync($"/pools/{bolaoId}/games")).Json(HttpStatusCode.OK)).EnumerateArray()
            .ToDictionary(j => j.Id(), j => j.GetProperty("apostadoEm").ValueKind != System.Text.Json.JsonValueKind.Null);

    [Fact]
    public async Task Organizador_marca_jogos_como_apostados_e_todos_veem()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        await Cenarios.EntrarAsync(turma.Membro, bolaoId);
        var a = (await Cenarios.JogarAsync(turma.Membro, bolaoId, 1, 2, 3, 4, 5, 6)).Id();
        var b = (await Cenarios.JogarAsync(turma.Membro, bolaoId, 7, 8, 9, 10, 11, 12)).Id();

        Assert.Equal("sem_permissao", await (await MarcarAsync(turma.Membro, bolaoId, true, a)).Codigo(HttpStatusCode.Forbidden));
        Assert.All((await ApostadosAsync(turma.Membro, bolaoId)).Values, Assert.False);

        await (await MarcarAsync(turma.Dono, bolaoId, true, a, b)).Json(HttpStatusCode.NoContent);
        Assert.All((await ApostadosAsync(turma.Membro, bolaoId)).Values, Assert.True);
        var meus = await (await turma.Membro.Http.GetAsync("/me/games")).Json(HttpStatusCode.OK);
        Assert.All(meus.EnumerateArray().Where(j => j.GetProperty("bolaoId").GetGuid() == bolaoId),
            j => Assert.NotEqual(System.Text.Json.JsonValueKind.Null, j.GetProperty("apostadoEm").ValueKind));

        await (await MarcarAsync(turma.Dono, bolaoId, false, b)).Json(HttpStatusCode.NoContent);
        var depois = await ApostadosAsync(turma.Membro, bolaoId);
        Assert.True(depois[a]);
        Assert.False(depois[b]);

        // Jogo de outro bolão não entra, e nada muda.
        var outroBolao = await Cenarios.BolaoAsync(api, turma);
        await Cenarios.EntrarAsync(turma.Membro, outroBolao);
        var deFora = (await Cenarios.JogarAsync(turma.Membro, outroBolao, 1, 2, 3, 4, 5, 6)).Id();
        Assert.Equal(HttpStatusCode.NotFound, (await MarcarAsync(turma.Dono, bolaoId, true, b, deFora)).StatusCode);
        Assert.False((await ApostadosAsync(turma.Membro, bolaoId))[b]);
    }

    [Fact]
    public async Task Jogo_apostado_nao_muda_nem_sai_ate_desmarcar()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        await Cenarios.EntrarAsync(turma.Membro, bolaoId);
        var jogo = (await Cenarios.JogarAsync(turma.Membro, bolaoId, 1, 2, 3, 4, 5, 6)).Id();
        await (await MarcarAsync(turma.Dono, bolaoId, true, jogo)).Json(HttpStatusCode.NoContent);

        var alterar = await turma.Membro.Http.PutAsJsonAsync($"/pools/{bolaoId}/games/{jogo}", new { dezenas = new[] { 7, 8, 9, 10, 11, 12 } });
        Assert.Equal("jogo_apostado", await alterar.Codigo(HttpStatusCode.UnprocessableEntity));
        Assert.Equal("jogo_apostado", await (await turma.Dono.Http.DeleteAsync($"/pools/{bolaoId}/games/{jogo}")).Codigo(HttpStatusCode.UnprocessableEntity));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await turma.Membro.Http.DeleteAsync($"/pools/{bolaoId}/members/{turma.Membro.Id}")).StatusCode);

        await (await MarcarAsync(turma.Dono, bolaoId, false, jogo)).Json(HttpStatusCode.NoContent);
        await (await turma.Membro.Http.PutAsJsonAsync($"/pools/{bolaoId}/games/{jogo}", new { dezenas = new[] { 7, 8, 9, 10, 11, 12 } })).Json(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Marcar_apostado_vale_depois_do_prazo_e_pede_os_dados()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        await Cenarios.EntrarAsync(turma.Membro, bolaoId);
        var jogo = (await Cenarios.JogarAsync(turma.Membro, bolaoId, 1, 2, 3, 4, 5, 6)).Id();
        api.Relogio.Advance(TimeSpan.FromDays(10));

        await (await MarcarAsync(turma.Dono, bolaoId, true, jogo)).Json(HttpStatusCode.NoContent);
        Assert.True((await ApostadosAsync(turma.Dono, bolaoId))[jogo]);

        var semNada = await (await turma.Dono.Http.PutAsJsonAsync($"/pools/{bolaoId}/games/played", new { })).Json(HttpStatusCode.BadRequest);
        Assert.True(semNada.GetProperty("errors").TryGetProperty("jogoIds", out _));
        Assert.True(semNada.GetProperty("errors").TryGetProperty("apostado", out _));
    }
}
