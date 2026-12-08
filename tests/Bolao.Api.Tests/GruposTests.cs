using System.Net;
using System.Net.Http.Json;

namespace Bolao.Api.Tests;

[Collection(ColecaoApi.Nome)]
public class GruposTests(ApiFixture api)
{
    [Fact]
    public async Task Criador_e_dono_e_convidado_entra_como_membro()
    {
        var grupo = await Cenarios.GrupoAsync(api);

        var detalhe = await (await grupo.Membro.Http.GetAsync($"/groups/{grupo.Id}")).Json(HttpStatusCode.OK);
        var meusGrupos = await (await grupo.Membro.Http.GetAsync("/groups")).Json(HttpStatusCode.OK);

        Assert.Equal("Membro", detalhe.GetProperty("meuPapel").GetString());
        var papeis = detalhe.GetProperty("membros").EnumerateArray()
            .ToDictionary(m => m.GetProperty("nome").GetString()!, m => m.GetProperty("papel").GetString());
        Assert.Equal("Dono", papeis["Dona Ana"]);
        Assert.Equal("Membro", papeis["Beto"]);
        Assert.Equal(2, Assert.Single(meusGrupos.EnumerateArray()).GetProperty("membros").GetInt32());
    }

    [Fact]
    public async Task Quem_nao_e_membro_nao_ve_o_grupo()
    {
        var grupo = await Cenarios.GrupoAsync(api);
        var estranho = await Usuarios.CriarAsync(api);

        Assert.Equal("nao_encontrado", await (await estranho.Http.GetAsync($"/groups/{grupo.Id}")).Codigo(HttpStatusCode.NotFound));
        Assert.Empty((await (await estranho.Http.GetAsync("/groups")).Json(HttpStatusCode.OK)).EnumerateArray());
    }

    [Fact]
    public async Task Membro_comum_nao_convida_nem_cria_bolao_ate_virar_admin()
    {
        var grupo = await Cenarios.GrupoAsync(api);

        Assert.Equal("sem_permissao", await (await grupo.Membro.Http.PostAsync($"/groups/{grupo.Id}/invites", null)).Codigo(HttpStatusCode.Forbidden));
        Assert.Equal("sem_permissao", await (await grupo.Membro.Http.PostAsJsonAsync($"/groups/{grupo.Id}/pools", new { })).Codigo(HttpStatusCode.Forbidden));

        // Só o dono promove.
        Assert.Equal(HttpStatusCode.Forbidden,
            (await grupo.Membro.Http.PatchAsJsonAsync($"/groups/{grupo.Id}/members/{grupo.Membro.Id}", new { papel = "Admin" })).StatusCode);
        await (await grupo.Dono.Http.PatchAsJsonAsync($"/groups/{grupo.Id}/members/{grupo.Membro.Id}", new { papel = "Admin" })).Json(HttpStatusCode.NoContent);

        await (await grupo.Membro.Http.PostAsync($"/groups/{grupo.Id}/invites", null)).Json(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Papel_do_dono_nao_pode_ser_alterado()
    {
        var grupo = await Cenarios.GrupoAsync(api);

        var resposta = await grupo.Dono.Http.PatchAsJsonAsync($"/groups/{grupo.Id}/members/{grupo.Dono.Id}", new { papel = "Membro" });

        Assert.Equal("regra_de_negocio", await resposta.Codigo(HttpStatusCode.UnprocessableEntity));
    }

    [Fact]
    public async Task Convite_traz_link_e_expira()
    {
        var grupo = await Cenarios.GrupoAsync(api);
        var convidado = await Usuarios.CriarAsync(api);

        var convite = await (await grupo.Dono.Http.PostAsJsonAsync($"/groups/{grupo.Id}/invites", new { validadeEmDias = 1 })).Json(HttpStatusCode.Created);
        var codigo = convite.GetProperty("codigo").GetString()!;
        Assert.Equal($"https://app.teste/convite/{codigo}", convite.GetProperty("link").GetString());

        api.Relogio.Advance(TimeSpan.FromDays(1));

        Assert.Equal("convite_invalido", await (await convidado.Http.PostAsync($"/invites/{codigo}/accept", null)).Codigo(HttpStatusCode.NotFound));
    }

    [Fact]
    public async Task Aceitar_convite_duas_vezes_nao_duplica_o_membro()
    {
        var grupo = await Cenarios.GrupoAsync(api);
        var convite = await (await grupo.Dono.Http.PostAsync($"/groups/{grupo.Id}/invites", null)).Json(HttpStatusCode.Created);

        await (await grupo.Membro.Http.PostAsync($"/invites/{convite.GetProperty("codigo").GetString()}/accept", null)).Json(HttpStatusCode.OK);

        var detalhe = await (await grupo.Dono.Http.GetAsync($"/groups/{grupo.Id}")).Json(HttpStatusCode.OK);
        Assert.Equal(2, detalhe.GetProperty("membros").GetArrayLength());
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

        var resposta = await usuario.Http.PostAsync("/groups", conteudo);

        Assert.Equal("requisicao_invalida", await resposta.Codigo(HttpStatusCode.BadRequest));
    }

    [Fact]
    public async Task Nome_do_grupo_e_obrigatorio()
    {
        var usuario = await Usuarios.CriarAsync(api);

        var erros = (await (await usuario.Http.PostAsJsonAsync("/groups", new { nome = " " })).Json(HttpStatusCode.BadRequest)).GetProperty("errors");

        Assert.True(erros.TryGetProperty("nome", out _));
    }
}
