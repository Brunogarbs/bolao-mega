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

        var convite = await (await turma.Dono.Http.PostAsJsonAsync($"/pools/{bolaoId}/invites", new { validadeEmDias = 1 })).Json(HttpStatusCode.Created);
        var codigo = convite.GetProperty("codigo").GetString()!;
        Assert.Equal($"https://app.teste/convite/{codigo}", convite.GetProperty("link").GetString());

        api.Relogio.Advance(TimeSpan.FromDays(1));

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

        var aceite = await Cenarios.ConvidarAsync(turma.Dono, bolaoId, atrasado);

        Assert.False(aceite.GetProperty("participando").GetBoolean());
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
}
