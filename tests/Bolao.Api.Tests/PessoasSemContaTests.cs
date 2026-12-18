using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Bolao.Api.Tests;

[Collection(ColecaoApi.Nome)]
public class PessoasSemContaTests(ApiFixture api)
{
    private static async Task<Guid> CadastrarAsync(UsuarioDeTeste organizador, Guid bolaoId, string nome) =>
        (await (await organizador.Http.PostAsJsonAsync($"/pools/{bolaoId}/people", new { nome })).Json(HttpStatusCode.Created)).Id("participacaoId");

    private static async Task<JsonElement> ParticipanteAsync(UsuarioDeTeste quem, Guid bolaoId, Guid participacaoId) =>
        (await (await quem.Http.GetAsync($"/pools/{bolaoId}")).Json(HttpStatusCode.OK)).GetProperty("participantes").EnumerateArray()
            .Single(p => p.Id("participacaoId") == participacaoId);

    private static async Task<string> LinkAsync(UsuarioDeTeste organizador, Guid bolaoId, Guid participacaoId) =>
        (await (await organizador.Http.PostAsync($"/pools/{bolaoId}/people/{participacaoId}/link", null)).Json(HttpStatusCode.Created))
            .GetProperty("codigo").GetString()!;

    [Fact]
    public async Task Organizador_cadastra_pessoa_sem_conta_joga_e_marca_pagamento_por_ela()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        await Cenarios.EntrarAsync(turma.Membro, bolaoId);
        var cida = await CadastrarAsync(turma.Dono, bolaoId, "Tia Cida");

        var participante = await ParticipanteAsync(turma.Membro, bolaoId, cida);
        Assert.Equal("Tia Cida", participante.GetProperty("nome").GetString());
        Assert.Equal(JsonValueKind.Null, participante.GetProperty("usuarioId").ValueKind);

        var jogo = await (await turma.Dono.Http.PostAsJsonAsync($"/pools/{bolaoId}/games", new { dezenas = new[] { 1, 2, 3, 4, 5, 6 }, participacaoId = cida }))
            .Json(HttpStatusCode.Created);
        Assert.Equal("Tia Cida", jogo.GetProperty("autorNome").GetString());
        Assert.Equal(JsonValueKind.Null, jogo.GetProperty("autorId").ValueKind);

        // Membro comum não joga em nome dos outros.
        var peloMembro = await turma.Membro.Http.PostAsJsonAsync($"/pools/{bolaoId}/games", new { dezenas = new[] { 7, 8, 9, 10, 11, 12 }, participacaoId = cida });
        Assert.Equal("sem_permissao", await peloMembro.Codigo(HttpStatusCode.Forbidden));
        Assert.Equal("sem_permissao", await (await turma.Membro.Http.PostAsJsonAsync($"/pools/{bolaoId}/people", new { nome = "Outro" })).Codigo(HttpStatusCode.Forbidden));

        await (await turma.Dono.Http.PatchAsJsonAsync($"/pools/{bolaoId}/shares/{cida}", new { pago = true })).Json(HttpStatusCode.OK);
        var resumo = await (await turma.Dono.Http.GetAsync($"/pools/{bolaoId}")).Json(HttpStatusCode.OK);
        Assert.Equal(1, resumo.GetProperty("pagantes").GetInt32());

        await (await turma.Dono.Http.PutAsJsonAsync($"/pools/{bolaoId}/prize", new { valor = 1000m })).Json(HttpStatusCode.NoContent);
        var rateio = await (await turma.Membro.Http.GetAsync($"/pools/{bolaoId}/split")).Json(HttpStatusCode.OK);
        Assert.Equal("Tia Cida", Assert.Single(rateio.GetProperty("partes").EnumerateArray()).GetProperty("nome").GetString());
    }

    [Fact]
    public async Task Nome_repetido_e_recusado_e_o_prazo_vale_como_para_quem_tem_conta()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        await Cenarios.EntrarAsync(turma.Membro, bolaoId);

        await CadastrarAsync(turma.Dono, bolaoId, "Tia Cida");
        Assert.Equal("nome_repetido", await (await turma.Dono.Http.PostAsJsonAsync($"/pools/{bolaoId}/people", new { nome = "tia  cida" })).Codigo(HttpStatusCode.UnprocessableEntity));
        Assert.Equal("nome_repetido", await (await turma.Dono.Http.PostAsJsonAsync($"/pools/{bolaoId}/people", new { nome = turma.Membro.Nome })).Codigo(HttpStatusCode.UnprocessableEntity));
        Assert.Equal(HttpStatusCode.BadRequest, (await turma.Dono.Http.PostAsJsonAsync($"/pools/{bolaoId}/people", new { nome = " " })).StatusCode);

        api.Relogio.Advance(TimeSpan.FromDays(10));
        Assert.Equal("prazo_encerrado", await (await turma.Dono.Http.PostAsJsonAsync($"/pools/{bolaoId}/people", new { nome = "Zeca" })).Codigo(HttpStatusCode.UnprocessableEntity));
    }

    [Fact]
    public async Task Remover_pessoa_sem_conta_segue_as_regras_de_quem_sai()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        var cida = await CadastrarAsync(turma.Dono, bolaoId, "Cida");
        var zeca = await CadastrarAsync(turma.Dono, bolaoId, "Zeca");
        await (await turma.Dono.Http.PostAsJsonAsync($"/pools/{bolaoId}/games", new { dezenas = new[] { 1, 2, 3, 4, 5, 6 }, participacaoId = zeca })).Json(HttpStatusCode.Created);
        await (await turma.Dono.Http.PatchAsJsonAsync($"/pools/{bolaoId}/shares/{cida}", new { pago = true })).Json(HttpStatusCode.OK);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await turma.Dono.Http.DeleteAsync($"/pools/{bolaoId}/people/{cida}")).StatusCode);
        await (await turma.Dono.Http.DeleteAsync($"/pools/{bolaoId}/people/{zeca}")).Json(HttpStatusCode.NoContent);
        Assert.Empty((await (await turma.Dono.Http.GetAsync($"/pools/{bolaoId}/games")).Json(HttpStatusCode.OK)).EnumerateArray());

        // A rota só serve para quem não tem conta.
        var dono = await ParticipanteAsync(turma.Dono, bolaoId, cida);
        var donoParticipacao = await Cenarios.EntrarAsync(turma.Dono, bolaoId);
        Assert.Equal(HttpStatusCode.NotFound, (await turma.Dono.Http.DeleteAsync($"/pools/{bolaoId}/people/{donoParticipacao}")).StatusCode);
        Assert.Equal("Cida", dono.GetProperty("nome").GetString());
    }

    [Fact]
    public async Task Pelo_link_pessoal_a_conta_fica_com_os_jogos_e_o_pagamento()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        var cida = await CadastrarAsync(turma.Dono, bolaoId, "Cida");
        await (await turma.Dono.Http.PostAsJsonAsync($"/pools/{bolaoId}/games", new { dezenas = new[] { 1, 2, 3, 4, 5, 6 }, participacaoId = cida })).Json(HttpStatusCode.Created);
        await (await turma.Dono.Http.PatchAsJsonAsync($"/pools/{bolaoId}/shares/{cida}", new { pago = true })).Json(HttpStatusCode.OK);

        var antigo = await LinkAsync(turma.Dono, bolaoId, cida);
        var codigo = await LinkAsync(turma.Dono, bolaoId, cida);
        var pessoa = await Usuarios.CriarAsync(api, "Maria Aparecida");
        // Um link novo substitui o anterior.
        Assert.Equal("convite_invalido", await (await pessoa.Http.PostAsync($"/invites/{antigo}/accept", null)).Codigo(HttpStatusCode.NotFound));

        // Vale mesmo depois do prazo de pagamento: a participação já existia.
        api.Relogio.Advance(TimeSpan.FromDays(10));
        await (await pessoa.Http.PostAsync($"/invites/{codigo}/accept", null)).Json(HttpStatusCode.OK);

        var bolao = await (await pessoa.Http.GetAsync($"/pools/{bolaoId}")).Json(HttpStatusCode.OK);
        Assert.Equal(cida, bolao.Id("minhaParticipacaoId"));
        var participante = await ParticipanteAsync(pessoa, bolaoId, cida);
        Assert.Equal(pessoa.Id, participante.Id("usuarioId"));
        Assert.Equal("Maria Aparecida", participante.GetProperty("nome").GetString());
        Assert.True(participante.GetProperty("pagou").GetBoolean());
        var jogo = Assert.Single((await (await pessoa.Http.GetAsync($"/pools/{bolaoId}/games")).Json(HttpStatusCode.OK)).EnumerateArray());
        Assert.Equal(pessoa.Id, jogo.Id("autorId"));

        // Vale uma vez só; e não dá mais para gerar link nem remover pela rota de quem não tem conta.
        var outra = await Usuarios.CriarAsync(api);
        Assert.Equal("convite_invalido", await (await outra.Http.PostAsync($"/invites/{codigo}/accept", null)).Codigo(HttpStatusCode.NotFound));
        Assert.Equal(HttpStatusCode.NotFound, (await turma.Dono.Http.PostAsync($"/pools/{bolaoId}/people/{cida}/link", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await turma.Dono.Http.DeleteAsync($"/pools/{bolaoId}/people/{cida}")).StatusCode);
    }

    [Fact]
    public async Task Quem_ja_participa_com_a_conta_nao_assume_o_cadastro_sem_conta()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        await Cenarios.EntrarAsync(turma.Membro, bolaoId);
        var cida = await CadastrarAsync(turma.Dono, bolaoId, "Cida");
        var codigo = await LinkAsync(turma.Dono, bolaoId, cida);

        Assert.Equal("regra_de_negocio", await (await turma.Membro.Http.PostAsync($"/invites/{codigo}/accept", null)).Codigo(HttpStatusCode.UnprocessableEntity));
        Assert.Equal(JsonValueKind.Null, (await ParticipanteAsync(turma.Dono, bolaoId, cida)).GetProperty("usuarioId").ValueKind);
    }

    [Fact]
    public async Task Quem_cria_a_conta_pelo_link_pessoal_ja_fica_com_a_participacao()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        var cida = await CadastrarAsync(turma.Dono, bolaoId, "Cida");
        var codigo = await LinkAsync(turma.Dono, bolaoId, cida);

        var http = api.NovoCliente();
        var login = "c" + Guid.NewGuid().ToString("N")[..10];
        var email = login + "@exemplo.com";
        await (await http.PostAsJsonAsync("/auth/register", new { nome = "Cida Souza", usuario = login, email, senha = Usuarios.SenhaPadrao, convite = codigo }))
            .Json(HttpStatusCode.Created);
        var (usuarioId, token) = Usuarios.LerLink(api.Emails.Para(email).Last().Corpo);
        var confirmacao = await (await http.PostAsJsonAsync("/auth/confirm-email", new { usuarioId, token, senha = Usuarios.SenhaPadrao, convite = codigo }))
            .Json(HttpStatusCode.OK);

        Assert.Equal(bolaoId, confirmacao.Id("bolaoId"));
        Assert.Equal(usuarioId, (await ParticipanteAsync(turma.Dono, bolaoId, cida)).Id("usuarioId"));
    }

    [Fact]
    public async Task Excluir_bolao_com_pessoa_sem_conta_e_link_pessoal()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        var cida = await CadastrarAsync(turma.Dono, bolaoId, "Cida");
        await LinkAsync(turma.Dono, bolaoId, cida);

        await (await turma.Dono.Http.DeleteAsync($"/pools/{bolaoId}")).Json(HttpStatusCode.NoContent);
        Assert.Equal(HttpStatusCode.NotFound, (await turma.Dono.Http.GetAsync($"/pools/{bolaoId}")).StatusCode);
    }
}
