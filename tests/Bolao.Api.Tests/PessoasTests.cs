using System.Net;
using System.Net.Http.Json;

namespace Bolao.Api.Tests;

[Collection(ColecaoApi.Nome)]
public class PessoasTests(ApiFixture api)
{
    [Fact]
    public async Task Criador_e_dono_e_convidado_entra_como_membro_ja_participando()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);

        var bolao = await (await turma.Membro.Http.GetAsync($"/pools/{bolaoId}")).Json(HttpStatusCode.OK);

        Assert.Equal("Membro", bolao.GetProperty("meuPapel").GetString());
        var papeis = bolao.GetProperty("membros").EnumerateArray()
            .ToDictionary(m => m.GetProperty("nome").GetString()!, m => m.GetProperty("papel").GetString());
        Assert.Equal("Dono", papeis["Dona Ana"]);
        Assert.Equal("Membro", papeis["Beto"]);
        Assert.Equal("Beto", Assert.Single(bolao.GetProperty("participantes").EnumerateArray()).GetProperty("nome").GetString());
    }

    [Fact]
    public async Task Membro_comum_nao_convida_ate_virar_admin()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);

        Assert.Equal("sem_permissao", await (await turma.Membro.Http.PostAsync($"/pools/{bolaoId}/invites", null)).Codigo(HttpStatusCode.Forbidden));

        // Só o dono promove.
        Assert.Equal(HttpStatusCode.Forbidden,
            (await turma.Membro.Http.PatchAsJsonAsync($"/pools/{bolaoId}/members/{turma.Membro.Id}", new { papel = "Admin" })).StatusCode);
        await (await turma.Dono.Http.PatchAsJsonAsync($"/pools/{bolaoId}/members/{turma.Membro.Id}", new { papel = "Admin" })).Json(HttpStatusCode.NoContent);

        await (await turma.Membro.Http.PostAsync($"/pools/{bolaoId}/invites", null)).Json(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Quem_nao_e_do_bolao_nao_convida_nem_muda_papel()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        var estranho = await Usuarios.CriarAsync(api);

        Assert.Equal(HttpStatusCode.NotFound, (await estranho.Http.PostAsync($"/pools/{bolaoId}/invites", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await estranho.Http.PatchAsJsonAsync($"/pools/{bolaoId}/members/{turma.Membro.Id}", new { papel = "Admin" })).StatusCode);
    }

    [Fact]
    public async Task Papel_do_dono_nao_pode_ser_alterado()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);

        var resposta = await turma.Dono.Http.PatchAsJsonAsync($"/pools/{bolaoId}/members/{turma.Dono.Id}", new { papel = "Membro" });

        Assert.Equal("regra_de_negocio", await resposta.Codigo(HttpStatusCode.UnprocessableEntity));
    }

    [Fact]
    public async Task Convite_traz_link_e_expira()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        var convidado = await Usuarios.CriarAsync(api);

        var convite = await (await turma.Dono.Http.PostAsync($"/pools/{bolaoId}/invites", null)).Json(HttpStatusCode.Created);
        var codigo = convite.GetProperty("codigo").GetString()!;
        Assert.Equal($"https://app.teste/convite/{codigo}", convite.GetProperty("link").GetString());

        api.Relogio.Advance(TimeSpan.FromDays(7));

        Assert.Equal("convite_invalido", await (await convidado.Http.PostAsync($"/invites/{codigo}/accept", null)).Codigo(HttpStatusCode.NotFound));
    }

    [Fact]
    public async Task Aceitar_convite_de_novo_nao_duplica_a_pessoa()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);

        var aceite = await Cenarios.ConvidarAsync(turma.Dono, bolaoId, turma.Membro);

        Assert.Equal(bolaoId, aceite.Id("bolaoId"));
        var bolao = await (await turma.Dono.Http.GetAsync($"/pools/{bolaoId}")).Json(HttpStatusCode.OK);
        Assert.Equal(2, bolao.GetProperty("membros").GetArrayLength());
        Assert.Equal(1, bolao.GetProperty("participantes").GetArrayLength());
    }

    [Fact]
    public async Task Convite_aceito_depois_do_prazo_de_pagamento_so_acompanha()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        var atrasado = await Usuarios.CriarAsync(api, "Caio");
        api.Relogio.Advance(TimeSpan.FromDays(9));

        await Cenarios.ConvidarAsync(turma.Dono, bolaoId, atrasado);

        var bolao = await (await atrasado.Http.GetAsync($"/pools/{bolaoId}")).Json(HttpStatusCode.OK);
        Assert.Equal(System.Text.Json.JsonValueKind.Null, bolao.GetProperty("minhaParticipacaoId").ValueKind);
    }

    [Theory]
    [InlineData("{\"nome\": ")]                       // JSON incompleto
    [InlineData("{\"nome\": 123}")]                   // tipo errado
    [InlineData("{\"nome\": \"Família\"}", true)] // texto em Latin-1, não UTF-8
    public async Task Corpo_malformado_e_400_e_nao_500(string corpo, bool latin1 = false)
    {
        var usuario = await Usuarios.CriarAsync(api);
        var bytes = latin1 ? System.Text.Encoding.Latin1.GetBytes(corpo) : System.Text.Encoding.UTF8.GetBytes(corpo);
        var conteudo = new ByteArrayContent(bytes);
        conteudo.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/json");

        var resposta = await usuario.Http.PostAsync("/pools", conteudo);

        Assert.Equal("requisicao_invalida", await resposta.Codigo(HttpStatusCode.BadRequest));
    }

    private static Task<HttpResponseMessage> RemoverAsync(UsuarioDeTeste quem, Guid bolaoId, UsuarioDeTeste alvo) =>
        quem.Http.DeleteAsync($"/pools/{bolaoId}/members/{alvo.Id}");

    private static async Task MarcarPagoAsync(UsuarioDeTeste organizador, Guid bolaoId, Guid participacaoId, bool pago) =>
        await (await organizador.Http.PatchAsJsonAsync($"/pools/{bolaoId}/shares/{participacaoId}", new { pago })).Json(HttpStatusCode.OK);

    [Fact]
    public async Task Sair_leva_os_proprios_jogos_e_da_para_voltar_pelo_link()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        await Cenarios.EntrarAsync(turma.Dono, bolaoId);
        await Cenarios.JogarAsync(turma.Membro, bolaoId, 1, 2, 3, 4, 5, 6);
        await Cenarios.JogarAsync(turma.Dono, bolaoId, 7, 8, 9, 10, 11, 12);
        var link = (await (await turma.Dono.Http.PostAsync($"/pools/{bolaoId}/invites", null)).Json(HttpStatusCode.Created)).GetProperty("codigo").GetString();

        await (await RemoverAsync(turma.Membro, bolaoId, turma.Membro)).Json(HttpStatusCode.NoContent);

        await (await turma.Membro.Http.GetAsync($"/pools/{bolaoId}")).Json(HttpStatusCode.NotFound);
        var bolao = await (await turma.Dono.Http.GetAsync($"/pools/{bolaoId}")).Json(HttpStatusCode.OK);
        Assert.Equal((1, 1, 1), (bolao.GetProperty("membros").GetArrayLength(), bolao.GetProperty("participantes").GetArrayLength(), bolao.GetProperty("jogosCadastrados").GetInt32()));
        await (await turma.Membro.Http.PostAsync($"/invites/{link}/accept", null)).Json(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Removido_perde_o_acesso_e_nao_volta_pelo_link_nem_pelo_convite_antigo()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        var caio = await Usuarios.CriarAsync(api, "Caio");
        var dani = await Usuarios.CriarAsync(api, "Dani");
        await (await turma.Dono.Http.PostAsJsonAsync($"/pools/{bolaoId}/invites/email", new { destinatario = caio.Login })).Json(HttpStatusCode.Accepted);
        await (await turma.Dono.Http.PostAsJsonAsync($"/pools/{bolaoId}/invites/email", new { destinatario = dani.Login })).Json(HttpStatusCode.Accepted);
        var link = (await (await turma.Dono.Http.PostAsync($"/pools/{bolaoId}/invites", null)).Json(HttpStatusCode.Created)).GetProperty("codigo").GetString();
        await (await caio.Http.PostAsync($"/invites/{link}/accept", null)).Json(HttpStatusCode.OK);

        await (await RemoverAsync(turma.Dono, bolaoId, caio)).Json(HttpStatusCode.NoContent);

        await (await caio.Http.GetAsync($"/pools/{bolaoId}")).Json(HttpStatusCode.NotFound);
        await (await caio.Http.PostAsync($"/invites/{link}/accept", null)).Json(HttpStatusCode.NotFound);
        Assert.Equal(0, (await (await caio.Http.GetAsync("/me/invites")).Json(HttpStatusCode.OK)).GetArrayLength());
        // O convite feito a outra pessoa continua de pé.
        Assert.Equal(1, (await (await dani.Http.GetAsync("/me/invites")).Json(HttpStatusCode.OK)).GetArrayLength());
        await (await RemoverAsync(turma.Dono, bolaoId, caio)).Json(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Quem_pagou_so_sai_depois_de_desfeito_o_pagamento()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        var participacao = await Cenarios.EntrarAsync(turma.Membro, bolaoId);
        await MarcarPagoAsync(turma.Dono, bolaoId, participacao, true);

        Assert.Equal("regra_de_negocio", await (await RemoverAsync(turma.Membro, bolaoId, turma.Membro)).Codigo(HttpStatusCode.UnprocessableEntity));
        Assert.Equal("regra_de_negocio", await (await RemoverAsync(turma.Dono, bolaoId, turma.Membro)).Codigo(HttpStatusCode.UnprocessableEntity));
        // Nada saiu pela metade.
        await (await turma.Membro.Http.GetAsync($"/pools/{bolaoId}")).Json(HttpStatusCode.OK);

        await MarcarPagoAsync(turma.Dono, bolaoId, participacao, false);
        await (await RemoverAsync(turma.Membro, bolaoId, turma.Membro)).Json(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Depois_do_prazo_quem_tem_jogos_fica_e_quem_nao_tem_sai()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        var caio = await Usuarios.CriarAsync(api, "Caio");
        await Cenarios.ConvidarAsync(turma.Dono, bolaoId, caio);
        await Cenarios.JogarAsync(turma.Membro, bolaoId, 1, 2, 3, 4, 5, 6);
        api.Relogio.Advance(TimeSpan.FromDays(10));

        await (await RemoverAsync(turma.Dono, bolaoId, turma.Membro)).Json(HttpStatusCode.UnprocessableEntity);
        await (await RemoverAsync(turma.Dono, bolaoId, caio)).Json(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Permissoes_para_remover()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        var admin = await Usuarios.CriarAsync(api, "Caio");
        await Cenarios.ConvidarAsync(turma.Dono, bolaoId, admin);
        await (await turma.Dono.Http.PatchAsJsonAsync($"/pools/{bolaoId}/members/{admin.Id}", new { papel = "Admin" })).Json(HttpStatusCode.NoContent);

        await (await RemoverAsync(turma.Membro, bolaoId, admin)).Json(HttpStatusCode.Forbidden);
        await (await RemoverAsync(admin, bolaoId, turma.Dono)).Json(HttpStatusCode.Forbidden);
        await (await RemoverAsync(turma.Dono, bolaoId, turma.Dono)).Json(HttpStatusCode.UnprocessableEntity);
        await (await RemoverAsync(await Usuarios.CriarAsync(api), bolaoId, turma.Membro)).Json(HttpStatusCode.NotFound);
        await (await RemoverAsync(admin, bolaoId, turma.Membro)).Json(HttpStatusCode.NoContent);
        await (await RemoverAsync(turma.Dono, bolaoId, admin)).Json(HttpStatusCode.NoContent);
    }

    /// <summary>Cadastro pelo link do convite: o código vai até o e-mail de confirmação e volta na confirmação.</summary>
    private async Task<(System.Text.Json.JsonElement Confirmacao, HttpClient Http, string Login)> CadastrarPeloConviteAsync(string codigo)
    {
        var http = api.NovoCliente();
        var login = "c" + Guid.NewGuid().ToString("N")[..10];
        var email = login + "@exemplo.com";
        await (await http.PostAsJsonAsync("/auth/register", new { nome = "Convidada", usuario = login, email, senha = Usuarios.SenhaPadrao, convite = codigo }))
            .Json(HttpStatusCode.Created);
        var corpo = api.Emails.Para(email).Last().Corpo;
        Assert.Contains($"convite={codigo}", corpo);
        var (usuarioId, token) = Usuarios.LerLink(corpo);
        var confirmacao = await (await http.PostAsJsonAsync("/auth/confirm-email", new { usuarioId, token, senha = Usuarios.SenhaPadrao, convite = codigo }))
            .Json(HttpStatusCode.OK);
        return (confirmacao, http, login);
    }

    [Fact]
    public async Task Quem_se_cadastra_pelo_convite_ja_entra_no_bolao_ao_confirmar_o_email()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        var codigo = (await (await turma.Dono.Http.PostAsync($"/pools/{bolaoId}/invites", null)).Json(HttpStatusCode.Created)).GetProperty("codigo").GetString()!;

        var (confirmacao, http, login) = await CadastrarPeloConviteAsync(codigo);

        Assert.Equal(bolaoId, confirmacao.GetProperty("bolaoId").GetGuid());
        // Entrando depois em qualquer navegador, o bolão já está lá, com a participação.
        var sessao = await (await http.PostAsJsonAsync("/auth/login", new { login, senha = Usuarios.SenhaPadrao })).Json(HttpStatusCode.OK);
        http.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", sessao.GetProperty("token").GetString());
        Assert.Equal(bolaoId, Assert.Single((await (await http.GetAsync("/pools")).Json(HttpStatusCode.OK)).EnumerateArray()).Id());
        var bolao = await (await http.GetAsync($"/pools/{bolaoId}")).Json(HttpStatusCode.OK);
        Assert.Equal(System.Text.Json.JsonValueKind.String, bolao.GetProperty("minhaParticipacaoId").ValueKind);
    }

    [Fact]
    public async Task Convite_vencido_so_confirma_o_email()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        var codigo = (await (await turma.Dono.Http.PostAsync($"/pools/{bolaoId}/invites", null)).Json(HttpStatusCode.Created)).GetProperty("codigo").GetString()!;
        api.Relogio.Advance(TimeSpan.FromDays(7));

        var (confirmacao, http, login) = await CadastrarPeloConviteAsync(codigo);

        Assert.Equal(System.Text.Json.JsonValueKind.Null, confirmacao.GetProperty("bolaoId").ValueKind);
        Assert.Equal(HttpStatusCode.OK, (await http.PostAsJsonAsync("/auth/login", new { login, senha = Usuarios.SenhaPadrao })).StatusCode);
    }
}
