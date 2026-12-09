using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Bolao.Api.Tests;

[Collection(ColecaoApi.Nome)]
public class BuscaTests(ApiFixture api)
{
    private sealed record BolaoDeTeste(Guid Id, string Codigo, string Nome);

    /// <summary>Nome único por chamada: a busca vê os bolões dos outros testes.</summary>
    private async Task<BolaoDeTeste> CriarBolaoAsync(UsuarioDeTeste dono, bool apareceNaBusca = true)
    {
        var agora = api.Relogio.GetUtcNow();
        var nome = $"Família Ótima {Guid.NewGuid():N}";
        var criado = await (await dono.Http.PostAsJsonAsync("/pools", new
        {
            nome, loteria = "MegaSena", concurso = 4_000, dezenasPorJogo = 6, valorPorPessoa = 50m,
            prazoParaJogos = agora.AddDays(10), prazoParaPagamento = agora.AddDays(9), apareceNaBusca,
        })).Json(HttpStatusCode.Created);
        var bolao = await (await dono.Http.GetAsync($"/pools/{criado.Id()}")).Json(HttpStatusCode.OK);
        Assert.Equal(apareceNaBusca, bolao.GetProperty("apareceNaBusca").GetBoolean());
        return new BolaoDeTeste(criado.Id(), bolao.GetProperty("codigo").GetString()!, nome);
    }

    private static async Task<JsonElement[]> ListaAsync(UsuarioDeTeste quem, string caminho) =>
        [.. (await (await quem.Http.GetAsync(caminho)).Json(HttpStatusCode.OK)).EnumerateArray()];

    private static Task<JsonElement[]> BuscarAsync(UsuarioDeTeste quem, string q) => ListaAsync(quem, $"/pools/search?q={Uri.EscapeDataString(q)}");

    private static Task<HttpResponseMessage> PedirAsync(UsuarioDeTeste quem, string codigo) =>
        quem.Http.PostAsJsonAsync("/join-requests", new { codigo });

    private static async Task<Guid> PedidoPendenteAsync(UsuarioDeTeste organizador, Guid bolaoId) =>
        Assert.Single(await ListaAsync(organizador, "/join-requests"), p => p.GetProperty("bolaoId").GetGuid() == bolaoId).Id();

    private static Task<HttpResponseMessage> ResponderAsync(UsuarioDeTeste quem, Guid pedido, string resposta) =>
        quem.Http.PostAsync($"/join-requests/{pedido}/{resposta}", null);

    private async Task<string> SituacaoAsync(UsuarioDeTeste quem, BolaoDeTeste bolao) =>
        Assert.Single(await BuscarAsync(quem, bolao.Codigo)).GetProperty("situacao").GetString()!;

    [Fact]
    public async Task Busca_pelo_nome_ignora_acentos_e_so_mostra_o_que_o_organizador_deixou()
    {
        var dono = await Usuarios.CriarAsync(api, "Dona Ana");
        var caio = await Usuarios.CriarAsync(api, "Caio");
        var visivel = await CriarBolaoAsync(dono);
        var escondido = await CriarBolaoAsync(dono, apareceNaBusca: false);

        var achado = Assert.Single(await BuscarAsync(caio, visivel.Nome.Replace("Família Ótima", "FAMILIA otima")));
        Assert.Equal((visivel.Codigo, "Dona Ana", "Nenhuma"),
            (achado.GetProperty("codigo").GetString(), achado.GetProperty("organizador").GetString(), achado.GetProperty("situacao").GetString()));
        Assert.Equal(JsonValueKind.Null, achado.GetProperty("bolaoId").ValueKind);
        Assert.Empty(await BuscarAsync(caio, escondido.Nome));
    }

    [Fact]
    public async Task Codigo_acha_mesmo_o_escondido_com_hifen_e_minusculas()
    {
        var dono = await Usuarios.CriarAsync(api, "Dona Ana");
        var bolao = await CriarBolaoAsync(dono, apareceNaBusca: false);

        Assert.Matches("^[0-9A-F]{8}$", bolao.Codigo);
        var digitado = $" {bolao.Codigo[..4]}-{bolao.Codigo[4..]} ".ToLowerInvariant();
        var achado = Assert.Single(await BuscarAsync(dono, digitado));
        Assert.Equal(("NoBolao", bolao.Id), (achado.GetProperty("situacao").GetString(), achado.GetProperty("bolaoId").GetGuid()));
    }

    [Theory]
    [InlineData("")]
    [InlineData("ab")]
    public async Task Busca_curta_demais_e_recusada(string q)
    {
        var caio = await Usuarios.CriarAsync(api, "Caio");
        await (await caio.Http.GetAsync($"/pools/search?q={q}")).Json(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Porcentagem_nao_e_curinga()
    {
        var dono = await Usuarios.CriarAsync(api, "Dona Ana");
        await CriarBolaoAsync(dono);
        Assert.Empty(await BuscarAsync(dono, "%%%"));
    }

    [Fact]
    public async Task Pedido_avisa_quem_criou_e_aprovado_entra_participando()
    {
        var dono = await Usuarios.CriarAsync(api, "Dona Ana");
        var caio = await Usuarios.CriarAsync(api, "Caio");
        var bolao = await CriarBolaoAsync(dono);

        await (await PedirAsync(caio, bolao.Codigo)).Json(HttpStatusCode.Accepted);
        await (await PedirAsync(caio, bolao.Codigo)).Json(HttpStatusCode.Accepted);

        var aviso = Assert.Single(api.Emails.Para(dono.Email), e => e.Assunto == "Alguém quer entrar no seu bolão");
        Assert.Contains("Caio", aviso.Corpo);
        Assert.Contains($"https://app.teste/boloes/{bolao.Id}", aviso.Corpo);
        Assert.Equal("Pendente", await SituacaoAsync(caio, bolao));
        Assert.Single(await ListaAsync(caio, "/me/join-requests"));
        // Antes do sim, nada do bolão aparece.
        await (await caio.Http.GetAsync($"/pools/{bolao.Id}")).Json(HttpStatusCode.NotFound);

        await (await ResponderAsync(dono, await PedidoPendenteAsync(dono, bolao.Id), "approve")).Json(HttpStatusCode.NoContent);

        Assert.Contains(api.Emails.Para(caio.Email), e => e.Assunto == "Seu pedido para entrar no bolão foi aceito");
        var resumo = await (await caio.Http.GetAsync($"/pools/{bolao.Id}")).Json(HttpStatusCode.OK);
        Assert.NotEqual(JsonValueKind.Null, resumo.GetProperty("minhaParticipacaoId").ValueKind);
        Assert.Empty(await ListaAsync(caio, "/me/join-requests"));
        Assert.Equal("ja_esta_no_bolao", (await (await PedirAsync(caio, bolao.Codigo)).Json(HttpStatusCode.UnprocessableEntity)).GetProperty("codigo").GetString());
    }

    [Fact]
    public async Task Recusado_nao_entra_e_so_pede_de_novo_depois_de_sete_dias()
    {
        var dono = await Usuarios.CriarAsync(api, "Dona Ana");
        var caio = await Usuarios.CriarAsync(api, "Caio");
        var bolao = await CriarBolaoAsync(dono);
        await PedirAsync(caio, bolao.Codigo);
        var pedido = await PedidoPendenteAsync(dono, bolao.Id);

        await (await ResponderAsync(dono, pedido, "reject")).Json(HttpStatusCode.NoContent);

        await (await caio.Http.GetAsync($"/pools/{bolao.Id}")).Json(HttpStatusCode.NotFound);
        Assert.Equal("Recusado", await SituacaoAsync(caio, bolao));
        await (await PedirAsync(caio, bolao.Codigo)).Json(HttpStatusCode.UnprocessableEntity);
        await (await ResponderAsync(dono, pedido, "approve")).Json(HttpStatusCode.UnprocessableEntity);

        api.Relogio.Advance(TimeSpan.FromDays(7));
        await (await PedirAsync(caio, bolao.Codigo)).Json(HttpStatusCode.Accepted);
    }

    [Fact]
    public async Task So_organizador_ve_e_responde_pedidos()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var caio = await Usuarios.CriarAsync(api, "Caio");
        var bolao = await CriarBolaoAsync(turma.Dono);
        await Cenarios.ConvidarAsync(turma.Dono, bolao.Id, turma.Membro);
        await PedirAsync(caio, bolao.Codigo);
        var pedido = await PedidoPendenteAsync(turma.Dono, bolao.Id);

        Assert.Empty(await ListaAsync(turma.Membro, "/join-requests"));
        await (await ResponderAsync(turma.Membro, pedido, "approve")).Json(HttpStatusCode.Forbidden);
        await (await ResponderAsync(caio, pedido, "approve")).Json(HttpStatusCode.NotFound);
        await (await turma.Membro.Http.DeleteAsync($"/me/join-requests/{pedido}")).Json(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Desistir_ou_entrar_pelo_convite_tira_o_pedido_da_lista()
    {
        var dono = await Usuarios.CriarAsync(api, "Dona Ana");
        var caio = await Usuarios.CriarAsync(api, "Caio");
        var bolao = await CriarBolaoAsync(dono);
        await PedirAsync(caio, bolao.Codigo);

        await (await caio.Http.DeleteAsync($"/me/join-requests/{await PedidoPendenteAsync(dono, bolao.Id)}")).Json(HttpStatusCode.NoContent);
        Assert.Empty(await ListaAsync(dono, "/join-requests"));

        await (await PedirAsync(caio, bolao.Codigo)).Json(HttpStatusCode.Accepted);
        // Pediu de novo no mesmo minuto: só um e-mail.
        Assert.Single(api.Emails.Para(dono.Email), e => e.Assunto == "Alguém quer entrar no seu bolão");
        await Cenarios.ConvidarAsync(dono, bolao.Id, caio);
        Assert.Empty(await ListaAsync(dono, "/join-requests"));
    }

    [Fact]
    public async Task Depois_do_prazo_de_pagamento_some_do_nome_mas_o_codigo_ainda_serve_para_acompanhar()
    {
        var dono = await Usuarios.CriarAsync(api, "Dona Ana");
        var caio = await Usuarios.CriarAsync(api, "Caio");
        var bolao = await CriarBolaoAsync(dono);
        api.Relogio.Advance(TimeSpan.FromDays(9));

        Assert.Empty(await BuscarAsync(caio, bolao.Nome));
        Assert.True(Assert.Single(await BuscarAsync(caio, bolao.Codigo)).GetProperty("soAcompanha").GetBoolean());

        await PedirAsync(caio, bolao.Codigo);
        await (await ResponderAsync(dono, await PedidoPendenteAsync(dono, bolao.Id), "approve")).Json(HttpStatusCode.NoContent);
        var resumo = await (await caio.Http.GetAsync($"/pools/{bolao.Id}")).Json(HttpStatusCode.OK);
        Assert.Equal(JsonValueKind.Null, resumo.GetProperty("minhaParticipacaoId").ValueKind);
    }

    [Fact]
    public async Task Excluir_a_conta_leva_os_pedidos_junto()
    {
        var dono = await Usuarios.CriarAsync(api, "Dona Ana");
        var caio = await Usuarios.CriarAsync(api, "Caio");
        var bolao = await CriarBolaoAsync(dono);
        await PedirAsync(caio, bolao.Codigo);

        await (await caio.Http.PostAsJsonAsync("/me/delete", new { senha = caio.Senha })).Json(HttpStatusCode.NoContent);

        Assert.Empty(await ListaAsync(dono, "/join-requests"));
    }
}
