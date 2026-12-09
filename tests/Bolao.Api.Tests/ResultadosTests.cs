using System.Net;
using System.Net.Http.Json;

namespace Bolao.Api.Tests;

[Collection(ColecaoApi.Nome)]
public class ResultadosTests(ApiFixture api)
{
    [Fact]
    public async Task Conferencia_sem_resultado_e_404()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);

        Assert.Equal("resultado_indisponivel", await (await turma.Membro.Http.GetAsync($"/pools/{bolaoId}/check")).Codigo(HttpStatusCode.NotFound));
    }

    [Fact]
    public async Task Resultado_informado_fica_publico_por_concurso()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        var concurso = (await (await turma.Dono.Http.GetAsync($"/pools/{bolaoId}")).Json(HttpStatusCode.OK)).GetProperty("concurso").GetInt32();

        await (await turma.Dono.Http.PutAsJsonAsync($"/pools/{bolaoId}/result",
            new { dezenas = new[] { 60, 50, 40, 30, 20, 10 }, dataDoSorteio = "2027-01-10" })).Json(HttpStatusCode.OK);

        var publico = await (await api.NovoCliente().GetAsync($"/draws/megasena/{concurso}")).Json(HttpStatusCode.OK);
        Assert.Equal([10, 20, 30, 40, 50, 60], publico.GetProperty("dezenas").Inteiros());
        Assert.Equal("Manual", publico.GetProperty("fonte").GetString());
        Assert.Equal("2027-01-10", publico.GetProperty("dataDoSorteio").GetString());
    }

    [Fact]
    public async Task Organizador_de_outro_bolao_nao_troca_o_resultado_do_concurso()
    {
        var turmaA = await Cenarios.TurmaAsync(api);
        var turmaB = await Cenarios.TurmaAsync(api);
        var concurso = 77_777;
        var agora = api.Relogio.GetUtcNow();
        async Task<Guid> BolaoDoConcurso(TurmaDeTeste turma) => (await (await turma.Dono.Http.PostAsJsonAsync($"/pools", new
        {
            nome = "Mesmo concurso", loteria = "MegaSena", concurso, dezenasPorJogo = 6, valorPorPessoa = 10m,
            prazoParaJogos = agora.AddDays(2), prazoParaPagamento = agora.AddDays(2),
        })).Json(HttpStatusCode.Created)).Id();
        var bolaoA = await BolaoDoConcurso(turmaA);
        var bolaoB = await BolaoDoConcurso(turmaB);

        await (await turmaA.Dono.Http.PutAsJsonAsync($"/pools/{bolaoA}/result", new { dezenas = new[] { 1, 2, 3, 4, 5, 6 } })).Json(HttpStatusCode.OK);

        var diferente = await turmaB.Dono.Http.PutAsJsonAsync($"/pools/{bolaoB}/result", new { dezenas = new[] { 7, 8, 9, 10, 11, 12 } });
        Assert.Equal("regra_de_negocio", await diferente.Codigo(HttpStatusCode.UnprocessableEntity));

        // As mesmas dezenas só confirmam; e quem informou pode corrigir.
        await (await turmaB.Dono.Http.PutAsJsonAsync($"/pools/{bolaoB}/result", new { dezenas = new[] { 6, 5, 4, 3, 2, 1 } })).Json(HttpStatusCode.OK);
        await (await turmaA.Dono.Http.PutAsJsonAsync($"/pools/{bolaoA}/result", new { dezenas = new[] { 1, 2, 3, 4, 5, 7 } })).Json(HttpStatusCode.OK);

        var conferenciaB = await (await turmaB.Dono.Http.GetAsync($"/pools/{bolaoB}/check")).Json(HttpStatusCode.OK);
        Assert.Equal([1, 2, 3, 4, 5, 7], conferenciaB.GetProperty("resultado").GetProperty("dezenas").Inteiros());
    }

    private async Task<Guid> BolaoDoConcursoAsync(TurmaDeTeste turma, int concurso, string loteria = "MegaSena")
    {
        var agora = api.Relogio.GetUtcNow();
        return (await (await turma.Dono.Http.PostAsJsonAsync("/pools", new
        {
            nome = "Concurso " + concurso, loteria, concurso, dezenasPorJogo = 6, valorPorPessoa = 10m,
            prazoParaJogos = agora.AddDays(2), prazoParaPagamento = agora.AddDays(2),
        })).Json(HttpStatusCode.Created)).Id();
    }

    private static async Task<string> BuscarAsync(UsuarioDeTeste quem, Guid bolaoId) =>
        (await (await quem.Http.PostAsync($"/pools/{bolaoId}/result/official", null)).Json(HttpStatusCode.OK)).GetProperty("situacao").GetString()!;

    [Fact]
    public async Task Resultado_oficial_vale_para_todos_os_boloes_do_concurso_e_substitui_o_digitado()
    {
        var (turmaA, turmaB) = (await Cenarios.TurmaAsync(api), await Cenarios.TurmaAsync(api));
        const int concurso = 88_001;
        var (bolaoA, bolaoB) = (await BolaoDoConcursoAsync(turmaA, concurso), await BolaoDoConcursoAsync(turmaB, concurso));
        await (await turmaA.Dono.Http.PutAsJsonAsync($"/pools/{bolaoA}/result", new { dezenas = new[] { 1, 2, 3, 4, 5, 6 } })).Json(HttpStatusCode.OK);

        api.Caixa.Sortear(concurso, 10, 20, 30, 40, 50, 60);
        Assert.Equal("Encontrado", await BuscarAsync(turmaB.Dono, bolaoB));

        foreach (var (quem, bolaoId) in new[] { (turmaA.Dono, bolaoA), (turmaB.Dono, bolaoB) })
        {
            var conferencia = await (await quem.Http.GetAsync($"/pools/{bolaoId}/check")).Json(HttpStatusCode.OK);
            Assert.Equal([10, 20, 30, 40, 50, 60], conferencia.GetProperty("resultado").GetProperty("dezenas").Inteiros());
            Assert.Equal("Api", conferencia.GetProperty("resultado").GetProperty("fonte").GetString());
            Assert.False(conferencia.GetProperty("possoCorrigir").GetBoolean());
        }

        // O oficial não se limpa, e buscar de novo não muda nada.
        Assert.Equal("regra_de_negocio", await (await turmaA.Dono.Http.DeleteAsync($"/pools/{bolaoA}/result")).Codigo(HttpStatusCode.UnprocessableEntity));
        Assert.Equal("Encontrado", await BuscarAsync(turmaA.Dono, bolaoA));
    }

    [Fact]
    public async Task Sem_sorteio_ou_com_a_caixa_fora_do_ar_nada_e_gravado()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await BolaoDoConcursoAsync(turma, 88_002, "MegaDaVirada");

        Assert.Equal("Falhou", await BuscarAsync(turma.Dono, bolaoId));
        api.Caixa.Concursos[88_002] = Bolao.Infra.Resultados.ResultadoConsultado.NaoSorteado;
        Assert.Equal("NaoSorteado", await BuscarAsync(turma.Dono, bolaoId));
        Assert.Equal("resultado_indisponivel", await (await turma.Dono.Http.GetAsync($"/pools/{bolaoId}/check")).Codigo(HttpStatusCode.NotFound));

        var estranho = await Usuarios.CriarAsync(api);
        Assert.Equal(HttpStatusCode.NotFound, (await estranho.Http.PostAsync($"/pools/{bolaoId}/result/official", null)).StatusCode);
    }

    [Fact]
    public async Task Concurso_sorteado_antes_do_prazo_nao_vira_resultado()
    {
        var turma = await Cenarios.TurmaAsync(api);
        const int concurso = 88_004;
        var bolaoId = await BolaoDoConcursoAsync(turma, concurso);
        var ontem = DateOnly.FromDateTime(api.Relogio.GetUtcNow().AddDays(-1).Date);
        api.Caixa.Concursos[concurso] = new(Bolao.Infra.Resultados.SituacaoDaConsulta.Encontrado, [1, 2, 3, 4, 5, 6], ontem);

        Assert.Equal("SorteadoAntesDoPrazo", await BuscarAsync(turma.Dono, bolaoId));
        Assert.Equal("resultado_indisponivel", await (await turma.Dono.Http.GetAsync($"/pools/{bolaoId}/check")).Codigo(HttpStatusCode.NotFound));
    }

    [Fact]
    public async Task Resultado_da_reserva_pode_ser_corrigido_ate_a_caixa_responder()
    {
        var (turmaA, turmaB) = (await Cenarios.TurmaAsync(api), await Cenarios.TurmaAsync(api));
        const int concurso = 88_005;
        var (bolaoA, bolaoB) = (await BolaoDoConcursoAsync(turmaA, concurso), await BolaoDoConcursoAsync(turmaB, concurso));
        async Task<System.Text.Json.JsonElement> ConferirAsync(UsuarioDeTeste quem, Guid bolaoId) =>
            await (await quem.Http.GetAsync($"/pools/{bolaoId}/check")).Json(HttpStatusCode.OK);

        api.Caixa.Concursos[concurso] = new(
            Bolao.Infra.Resultados.SituacaoDaConsulta.Encontrado, [1, 2, 3, 4, 5, 6], new DateOnly(2030, 1, 1), Bolao.Domain.Resultados.FonteDoResultado.Reserva);
        Assert.Equal("Encontrado", await BuscarAsync(turmaA.Dono, bolaoA));

        var daReserva = await ConferirAsync(turmaB.Dono, bolaoB);
        Assert.Equal("Reserva", daReserva.GetProperty("resultado").GetProperty("fonte").GetString());
        Assert.True(daReserva.GetProperty("possoCorrigir").GetBoolean());
        Assert.False(daReserva.GetProperty("possoLimpar").GetBoolean());

        await (await turmaB.Dono.Http.PutAsJsonAsync($"/pools/{bolaoB}/result", new { dezenas = new[] { 1, 2, 3, 4, 5, 7 } })).Json(HttpStatusCode.OK);
        Assert.Equal("CorrecaoMantida", await BuscarAsync(turmaA.Dono, bolaoA));
        var corrigido = await ConferirAsync(turmaA.Dono, bolaoA);
        Assert.Equal([1, 2, 3, 4, 5, 7], corrigido.GetProperty("resultado").GetProperty("dezenas").Inteiros());

        api.Caixa.Sortear(concurso, 1, 2, 3, 4, 5, 8);
        Assert.Equal("Encontrado", await BuscarAsync(turmaA.Dono, bolaoA));
        Assert.Equal("Api", (await ConferirAsync(turmaB.Dono, bolaoB)).GetProperty("resultado").GetProperty("fonte").GetString());
    }

    [Fact]
    public async Task So_quem_digitou_limpa_o_resultado()
    {
        var (turmaA, turmaB) = (await Cenarios.TurmaAsync(api), await Cenarios.TurmaAsync(api));
        const int concurso = 88_003;
        var (bolaoA, bolaoB) = (await BolaoDoConcursoAsync(turmaA, concurso), await BolaoDoConcursoAsync(turmaB, concurso));
        await Cenarios.ConvidarAsync(turmaA.Dono, bolaoA, turmaA.Membro);
        await (await turmaA.Dono.Http.PutAsJsonAsync($"/pools/{bolaoA}/result", new { dezenas = new[] { 1, 2, 3, 4, 5, 6 } })).Json(HttpStatusCode.OK);

        Assert.True((await (await turmaA.Dono.Http.GetAsync($"/pools/{bolaoA}/check")).Json(HttpStatusCode.OK)).GetProperty("possoLimpar").GetBoolean());
        Assert.False((await (await turmaB.Dono.Http.GetAsync($"/pools/{bolaoB}/check")).Json(HttpStatusCode.OK)).GetProperty("possoLimpar").GetBoolean());
        Assert.Equal("sem_permissao", await (await turmaA.Membro.Http.DeleteAsync($"/pools/{bolaoA}/result")).Codigo(HttpStatusCode.Forbidden));
        Assert.Equal("regra_de_negocio", await (await turmaB.Dono.Http.DeleteAsync($"/pools/{bolaoB}/result")).Codigo(HttpStatusCode.UnprocessableEntity));

        await (await turmaA.Dono.Http.DeleteAsync($"/pools/{bolaoA}/result")).Json(HttpStatusCode.NoContent);

        Assert.Equal("resultado_indisponivel", await (await turmaB.Dono.Http.GetAsync($"/pools/{bolaoB}/check")).Codigo(HttpStatusCode.NotFound));
        // Limpar de novo não é erro, e depois outro organizador pode informar.
        await (await turmaA.Dono.Http.DeleteAsync($"/pools/{bolaoA}/result")).Json(HttpStatusCode.NoContent);
        await (await turmaB.Dono.Http.PutAsJsonAsync($"/pools/{bolaoB}/result", new { dezenas = new[] { 7, 8, 9, 10, 11, 12 } })).Json(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Resultado_invalido_e_recusado()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);

        var resposta = await turma.Dono.Http.PutAsJsonAsync($"/pools/{bolaoId}/result", new { dezenas = new[] { 1, 2, 3, 4, 5 } });

        Assert.Equal("regra_de_negocio", await resposta.Codigo(HttpStatusCode.UnprocessableEntity));
    }

    [Fact]
    public async Task Loteria_desconhecida_em_draws_e_404()
    {
        Assert.Equal("nao_encontrado", await (await api.NovoCliente().GetAsync("/draws/lotofacil/1")).Codigo(HttpStatusCode.NotFound));
    }
}
