using System.Net;
using System.Net.Http.Json;
using Bolao.Infra.Persistencia;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Bolao.Api.Tests;

[Collection(ColecaoApi.Nome)]
public class BoloesTests(ApiFixture api)
{
    [Fact]
    public async Task Bolao_do_inicio_ao_rateio()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma, dezenasPorJogo: 6, valorPorPessoa: 50m);
        var participacaoAna = await Cenarios.EntrarAsync(turma.Dono, bolaoId);
        var participacaoBeto = await Cenarios.EntrarAsync(turma.Membro, bolaoId);

        await Cenarios.JogarAsync(turma.Dono, bolaoId, 4, 8, 15, 16, 23, 42);   // sena
        await Cenarios.JogarAsync(turma.Membro, bolaoId, 4, 8, 15, 16, 1, 2);   // quadra
        await Cenarios.JogarAsync(turma.Membro, bolaoId, 10, 11, 12, 13, 14, 17);

        // Pagamentos: só o organizador marca.
        foreach (var participacao in new[] { participacaoAna, participacaoBeto })
            await (await turma.Dono.Http.PatchAsJsonAsync($"/pools/{bolaoId}/shares/{participacao}", new { pago = true })).Json(HttpStatusCode.OK);

        var resumo = await (await turma.Membro.Http.GetAsync($"/pools/{bolaoId}")).Json(HttpStatusCode.OK);
        Assert.Equal(6m, resumo.GetProperty("precoPorJogo").GetDecimal());
        Assert.Equal(2, resumo.GetProperty("pagantes").GetInt32());
        Assert.Equal(100m, resumo.GetProperty("arrecadado").GetDecimal());
        Assert.Equal(16, resumo.GetProperty("jogosQueCabem").GetInt64());   // floor(100 / 6)
        Assert.Equal(4m, resumo.GetProperty("sobra").GetDecimal());
        Assert.Equal(3, resumo.GetProperty("jogosCadastrados").GetInt32());
        Assert.Equal(participacaoBeto, resumo.Id("minhaParticipacaoId"));
        Assert.Equal("Membro", resumo.GetProperty("meuPapel").GetString());

        // Resultado e conferência.
        Cenarios.EncerrarJogos(api);
        await (await turma.Dono.Http.PutAsJsonAsync($"/pools/{bolaoId}/result", new { dezenas = new[] { 42, 23, 16, 15, 8, 4 } })).Json(HttpStatusCode.OK);
        var conferencia = await (await turma.Membro.Http.GetAsync($"/pools/{bolaoId}/check")).Json(HttpStatusCode.OK);
        var jogos = conferencia.GetProperty("jogos").EnumerateArray().ToList();
        Assert.Equal([6, 4, 0], jogos.Select(j => j.GetProperty("acertos").GetInt32()));
        Assert.Equal("Dona Ana", jogos[0].GetProperty("autorNome").GetString());
        Assert.Equal(turma.Dono.Id, jogos[0].Id("autorId"));
        Assert.Equal([4, 8, 15, 16], jogos[1].GetProperty("dezenasAcertadas").Inteiros());
        Assert.Equal(1, conferencia.GetProperty("totais").GetProperty("senas").GetInt64());
        Assert.Equal(1, conferencia.GetProperty("totais").GetProperty("quadras").GetInt64());

        // Prêmio e rateio.
        Assert.Equal("premio_nao_informado", await (await turma.Membro.Http.GetAsync($"/pools/{bolaoId}/split")).Codigo(HttpStatusCode.Conflict));
        await (await turma.Dono.Http.PutAsJsonAsync($"/pools/{bolaoId}/prize", new { valor = 1000.01m })).Json(HttpStatusCode.NoContent);

        var rateio = await (await turma.Membro.Http.GetAsync($"/pools/{bolaoId}/split")).Json(HttpStatusCode.OK);
        Assert.Equal(500m, rateio.GetProperty("valorPorPessoa").GetDecimal());
        Assert.Equal(0.01m, rateio.GetProperty("sobra").GetDecimal());
        Assert.Equal(2, rateio.GetProperty("partes").GetArrayLength());
        Assert.Contains("contador", rateio.GetProperty("aviso").GetString());

        await (await turma.Dono.Http.PatchAsJsonAsync($"/pools/{bolaoId}/split/{participacaoBeto}", new { recebeu = true })).Json(HttpStatusCode.NoContent);
        rateio = await (await turma.Membro.Http.GetAsync($"/pools/{bolaoId}/split")).Json(HttpStatusCode.OK);
        var parteBeto = rateio.GetProperty("partes").EnumerateArray().Single(p => p.Id("participacaoId") == participacaoBeto);
        Assert.Equal(JsonValueKindString, parteBeto.GetProperty("recebidoEm").ValueKind);
    }

    private const System.Text.Json.JsonValueKind JsonValueKindString = System.Text.Json.JsonValueKind.String;

    [Fact]
    public async Task Quem_nao_pagou_fica_fora_do_rateio()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        var participacaoAna = await Cenarios.EntrarAsync(turma.Dono, bolaoId);
        var participacaoBeto = await Cenarios.EntrarAsync(turma.Membro, bolaoId);
        await (await turma.Dono.Http.PatchAsJsonAsync($"/pools/{bolaoId}/shares/{participacaoAna}", new { pago = true })).Json(HttpStatusCode.OK);
        await (await turma.Dono.Http.PutAsJsonAsync($"/pools/{bolaoId}/prize", new { valor = 300m })).Json(HttpStatusCode.NoContent);

        var rateio = await (await turma.Dono.Http.GetAsync($"/pools/{bolaoId}/split")).Json(HttpStatusCode.OK);

        Assert.Equal(300m, rateio.GetProperty("valorPorPessoa").GetDecimal());
        Assert.Equal(participacaoAna, Assert.Single(rateio.GetProperty("partes").EnumerateArray()).Id("participacaoId"));
        Assert.Equal(participacaoBeto, Assert.Single(rateio.GetProperty("naoPagantes").EnumerateArray()).Id("participacaoId"));

        // E quem não pagou não pode ser marcado como "recebeu".
        var recebeu = await turma.Dono.Http.PatchAsJsonAsync($"/pools/{bolaoId}/split/{participacaoBeto}", new { recebeu = true });
        Assert.Equal("regra_de_negocio", await recebeu.Codigo(HttpStatusCode.UnprocessableEntity));
    }

    [Fact]
    public async Task Membro_comum_nao_marca_pagamento_nem_informa_premio()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        var participacaoBeto = await Cenarios.EntrarAsync(turma.Membro, bolaoId);

        Assert.Equal(HttpStatusCode.Forbidden, (await turma.Membro.Http.PatchAsJsonAsync($"/pools/{bolaoId}/shares/{participacaoBeto}", new { pago = true })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await turma.Membro.Http.PutAsJsonAsync($"/pools/{bolaoId}/prize", new { valor = 10m })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await turma.Membro.Http.PutAsJsonAsync($"/pools/{bolaoId}/result", new { dezenas = new[] { 1, 2, 3, 4, 5, 6 } })).StatusCode);
    }

    [Fact]
    public async Task Quem_nao_e_do_bolao_nao_ve_nem_entra_no_bolao()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        var estranho = await Usuarios.CriarAsync(api);

        Assert.Equal(HttpStatusCode.NotFound, (await estranho.Http.GetAsync($"/pools/{bolaoId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await estranho.Http.PostAsync($"/pools/{bolaoId}/shares", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await estranho.Http.GetAsync($"/pools/{bolaoId}/games")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await estranho.Http.GetAsync($"/pools/{bolaoId}/check")).StatusCode);
    }

    [Fact]
    public async Task Entrar_no_bolao_e_idempotente_e_fecha_no_prazo_de_pagamento()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);

        var primeira = await turma.Dono.Http.PostAsync($"/pools/{bolaoId}/shares", null);
        var segunda = await turma.Dono.Http.PostAsync($"/pools/{bolaoId}/shares", null);
        Assert.Equal((await primeira.Json(HttpStatusCode.Created)).Id(), (await segunda.Json(HttpStatusCode.OK)).Id());

        var semEntrar = await Cenarios.BolaoAsync(api, turma);
        api.Relogio.Advance(TimeSpan.FromDays(9));

        Assert.Equal("prazo_encerrado", await (await turma.Dono.Http.PostAsync($"/pools/{semEntrar}/shares", null)).Codigo(HttpStatusCode.UnprocessableEntity));
    }

    [Fact]
    public async Task Lista_so_os_boloes_de_quem_esta_logado()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        await Cenarios.JogarAsync(turma.Membro, bolaoId, 1, 2, 3, 4, 5, 6);
        var estranho = await Usuarios.CriarAsync(api);

        var bolao = Assert.Single((await (await turma.Membro.Http.GetAsync("/pools")).Json(HttpStatusCode.OK)).EnumerateArray());

        Assert.Equal(bolaoId, bolao.Id());
        Assert.Equal("Membro", bolao.GetProperty("meuPapel").GetString());
        Assert.Equal(1, bolao.GetProperty("participantes").GetInt32());   // o dono ainda não entrou
        Assert.Equal(1, bolao.GetProperty("jogosCadastrados").GetInt32());
        Assert.Empty((await (await estranho.Http.GetAsync("/pools")).Json(HttpStatusCode.OK)).EnumerateArray());
    }

    [Fact]
    public async Task So_quem_criou_exclui_o_bolao_e_o_resultado_do_concurso_fica()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        var outro = await Cenarios.BolaoAsync(api, turma);
        await Cenarios.EntrarAsync(turma.Dono, bolaoId);
        var original = (await Cenarios.JogarAsync(turma.Membro, bolaoId, 1, 2, 3, 4, 5, 6)).Id();
        await (await turma.Membro.Http.PostAsJsonAsync($"/pools/{outro}/games/import", new { jogoIds = new[] { original } })).Json(HttpStatusCode.OK);
        var concurso = (await (await turma.Dono.Http.GetAsync($"/pools/{bolaoId}")).Json(HttpStatusCode.OK)).GetProperty("concurso").GetInt32();
        api.Caixa.Sortear(concurso, 1, 2, 3, 4, 5, 6);
        await (await turma.Dono.Http.PostAsync($"/pools/{bolaoId}/result/official", null)).Json(HttpStatusCode.OK);
        await (await turma.Dono.Http.PatchAsJsonAsync($"/pools/{bolaoId}/members/{turma.Membro.Id}", new { papel = "Admin" })).Json(HttpStatusCode.NoContent);
        var resumo = await (await turma.Dono.Http.GetAsync($"/pools/{bolaoId}")).Json(HttpStatusCode.OK);
        var estranho = await Usuarios.CriarAsync(api);

        // Nem admin nem quem é de fora.
        Assert.True(resumo.GetProperty("possoExcluir").GetBoolean());
        Assert.False((await (await turma.Membro.Http.GetAsync($"/pools/{bolaoId}")).Json(HttpStatusCode.OK)).GetProperty("possoExcluir").GetBoolean());
        Assert.Equal("sem_permissao", await (await turma.Membro.Http.DeleteAsync($"/pools/{bolaoId}")).Codigo(HttpStatusCode.Forbidden));
        Assert.Equal(HttpStatusCode.NotFound, (await estranho.Http.DeleteAsync($"/pools/{bolaoId}")).StatusCode);

        await (await turma.Dono.Http.DeleteAsync($"/pools/{bolaoId}")).Json(HttpStatusCode.NoContent);

        Assert.Equal(HttpStatusCode.NotFound, (await turma.Dono.Http.GetAsync($"/pools/{bolaoId}")).StatusCode);
        Assert.Equal(outro, Assert.Single((await (await turma.Membro.Http.GetAsync("/pools")).Json(HttpStatusCode.OK)).EnumerateArray()).Id());
        // O jogo copiado para o outro bolão e o resultado compartilhado continuam.
        Assert.Single((await (await turma.Membro.Http.GetAsync($"/pools/{outro}/games")).Json(HttpStatusCode.OK)).EnumerateArray());
        using var escopo = api.Fabrica.Services.CreateScope();
        Assert.True(await escopo.ServiceProvider.GetRequiredService<BolaoDbContext>().Resultados.AnyAsync(r => r.Concurso == concurso && r.BolaoId == null));
    }

    [Fact]
    public async Task Preco_da_aposta_vem_da_configuracao_mesmo_se_outro_for_informado()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var padrao = await Cenarios.BolaoAsync(api, turma, dezenasPorJogo: 8);
        var agora = api.Relogio.GetUtcNow();
        var informado = await (await turma.Dono.Http.PostAsJsonAsync($"/pools", new
        {
            nome = "Preço inventado", loteria = "MegaDaVirada", concurso = 2955, dezenasPorJogo = 7, valorPorPessoa = 100m,
            precoDaApostaSimples = 5m, prazoParaJogos = agora.AddDays(5), prazoParaPagamento = agora.AddDays(5),
        })).Json(HttpStatusCode.Created);

        Assert.Equal(168m, (await (await turma.Dono.Http.GetAsync($"/pools/{padrao}")).Json(HttpStatusCode.OK)).GetProperty("precoPorJogo").GetDecimal());
        Assert.Equal(42m, (await (await turma.Dono.Http.GetAsync($"/pools/{informado.Id()}")).Json(HttpStatusCode.OK)).GetProperty("precoPorJogo").GetDecimal());
    }

    [Fact]
    public async Task Bolao_invalido_e_recusado()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var agora = api.Relogio.GetUtcNow();

        var faltando = await turma.Dono.Http.PostAsJsonAsync($"/pools", new { nome = "Sem nada" });
        var modalidade = await turma.Dono.Http.PostAsJsonAsync($"/pools", new
        {
            nome = "21 dezenas", loteria = "MegaSena", concurso = 1, dezenasPorJogo = 21, valorPorPessoa = 50m,
            prazoParaJogos = agora.AddDays(1), prazoParaPagamento = agora.AddDays(1),
        });
        var prazoPassado = await turma.Dono.Http.PostAsJsonAsync($"/pools", new
        {
            nome = "Atrasado", loteria = "MegaSena", concurso = 1, dezenasPorJogo = 6, valorPorPessoa = 50m,
            prazoParaJogos = agora.AddDays(-1), prazoParaPagamento = agora.AddDays(1),
        });

        Assert.True((await faltando.Json(HttpStatusCode.BadRequest)).GetProperty("errors").TryGetProperty("loteria", out _));
        Assert.Equal("regra_de_negocio", await modalidade.Codigo(HttpStatusCode.UnprocessableEntity));
        Assert.Equal("regra_de_negocio", await prazoPassado.Codigo(HttpStatusCode.UnprocessableEntity));
    }

    /// <summary>O Postgres guarda microssegundos: sem arredondar, reenviar o mesmo prazo já vencido pareceria uma mudança.</summary>
    private static DateTimeOffset EmSegundos(DateTimeOffset data) => DateTimeOffset.FromUnixTimeSeconds(data.ToUnixTimeSeconds());

    private static object Dados(DateTimeOffset prazo, string nome = "Nome novo", string loteria = "MegaSena", int concurso = 91_000, int dezenas = 6, decimal valor = 50m) =>
        new { nome, loteria, concurso, dezenasPorJogo = dezenas, valorPorPessoa = valor, prazoParaJogos = prazo, prazoParaPagamento = prazo };

    [Fact]
    public async Task Organizador_edita_os_dados_do_bolao()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        var prazo = api.Relogio.GetUtcNow().AddDays(20);

        Assert.Equal("sem_permissao", await (await turma.Membro.Http.PutAsJsonAsync($"/pools/{bolaoId}", Dados(prazo))).Codigo(HttpStatusCode.Forbidden));
        var estranho = await Usuarios.CriarAsync(api);
        Assert.Equal(HttpStatusCode.NotFound, (await estranho.Http.PutAsJsonAsync($"/pools/{bolaoId}", Dados(prazo))).StatusCode);

        await (await turma.Dono.Http.PutAsJsonAsync($"/pools/{bolaoId}", Dados(prazo, "Virada certa", "MegaDaVirada", 91_001, 8, 75m))).Json(HttpStatusCode.NoContent);

        var bolao = await (await turma.Membro.Http.GetAsync($"/pools/{bolaoId}")).Json(HttpStatusCode.OK);
        Assert.Equal("Virada certa", bolao.GetProperty("nome").GetString());
        Assert.Equal("MegaDaVirada", bolao.GetProperty("loteria").GetString());
        Assert.Equal(91_001, bolao.GetProperty("concurso").GetInt32());
        Assert.Equal(168m, bolao.GetProperty("precoPorJogo").GetDecimal());
        Assert.Equal(75m, bolao.GetProperty("valorPorPessoa").GetDecimal());
        Assert.Equal(prazo, bolao.GetProperty("prazoParaJogos").GetDateTimeOffset(), TimeSpan.FromMilliseconds(1));

        var vazio = await turma.Dono.Http.PutAsJsonAsync($"/pools/{bolaoId}", new { nome = "" });
        Assert.True((await vazio.Json(HttpStatusCode.BadRequest)).GetProperty("errors").TryGetProperty("concurso", out _));
    }

    [Fact]
    public async Task Edicao_respeita_jogos_pagamentos_e_resultado()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        var prazo = EmSegundos(api.Relogio.GetUtcNow().AddDays(20));
        async Task RecusadoAsync(object dados) =>
            Assert.Equal("regra_de_negocio", await (await turma.Dono.Http.PutAsJsonAsync($"/pools/{bolaoId}", dados)).Codigo(HttpStatusCode.UnprocessableEntity));

        var participacao = await Cenarios.EntrarAsync(turma.Membro, bolaoId);
        await Cenarios.JogarAsync(turma.Membro, bolaoId, 1, 2, 3, 4, 5, 6);
        await (await turma.Dono.Http.PatchAsJsonAsync($"/pools/{bolaoId}/shares/{participacao}", new { pago = true })).Json(HttpStatusCode.OK);

        await RecusadoAsync(Dados(prazo, dezenas: 7));
        await RecusadoAsync(Dados(prazo, valor: 60m));

        // O concurso errado se corrige mesmo com jogos e pagamentos, e a conferência passa a ser a do novo.
        await (await turma.Dono.Http.PutAsJsonAsync($"/pools/{bolaoId}", Dados(prazo, concurso: 91_002))).Json(HttpStatusCode.NoContent);
        api.Relogio.Advance(TimeSpan.FromDays(21));
        await (await turma.Dono.Http.PutAsJsonAsync($"/pools/{bolaoId}/result", new { dezenas = new[] { 1, 2, 3, 4, 5, 6 } })).Json(HttpStatusCode.OK);
        await RecusadoAsync(Dados(prazo.AddDays(1), concurso: 91_002));
        await RecusadoAsync(Dados(prazo.AddDays(1), concurso: 91_003));
        await (await turma.Dono.Http.PutAsJsonAsync($"/pools/{bolaoId}", Dados(prazo, concurso: 91_003))).Json(HttpStatusCode.NoContent);
        Assert.Equal("resultado_indisponivel", await (await turma.Dono.Http.GetAsync($"/pools/{bolaoId}/check")).Codigo(HttpStatusCode.NotFound));
    }

    [Fact]
    public async Task Depois_do_sorteio_nao_da_para_reabrir_os_jogos_trocando_o_concurso()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        await Cenarios.JogarAsync(turma.Membro, bolaoId, 1, 2, 3, 4, 5, 6);
        const int concurso = 91_010;
        var prazo = EmSegundos(api.Relogio.GetUtcNow().AddDays(2));
        Task<HttpResponseMessage> EditarAsync(DateTimeOffset prazoParaJogos, int numero) =>
            turma.Dono.Http.PutAsJsonAsync($"/pools/{bolaoId}", Dados(prazoParaJogos, concurso: numero));
        await (await EditarAsync(prazo, concurso)).Json(HttpStatusCode.NoContent);

        api.Relogio.Advance(TimeSpan.FromDays(3));
        api.Caixa.Concursos[concurso] = new(Bolao.Infra.Resultados.SituacaoDaConsulta.Encontrado, [7, 8, 9, 10, 11, 12], DateOnly.FromDateTime(api.Relogio.GetUtcNow().Date));
        await (await turma.Dono.Http.PostAsync($"/pools/{bolaoId}/result/official", null)).Json(HttpStatusCode.OK);

        var reaberto = EmSegundos(api.Relogio.GetUtcNow().AddDays(1));
        await (await EditarAsync(prazo, 99_999)).Json(HttpStatusCode.NoContent);
        await (await EditarAsync(reaberto, 99_999)).Json(HttpStatusCode.NoContent);
        await Cenarios.JogarAsync(turma.Membro, bolaoId, 7, 8, 9, 10, 11, 12);

        Assert.Equal("regra_de_negocio", await (await EditarAsync(reaberto, concurso)).Codigo(HttpStatusCode.UnprocessableEntity));
    }
}
