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

    private static Task<HttpResponseMessage> DigitarAsync(UsuarioDeTeste quem, Guid bolaoId, params int[] dezenas) =>
        quem.Http.PutAsJsonAsync($"/pools/{bolaoId}/result", new { dezenas });

    private static async Task<System.Text.Json.JsonElement> ConferirAsync(UsuarioDeTeste quem, Guid bolaoId) =>
        await (await quem.Http.GetAsync($"/pools/{bolaoId}/check")).Json(HttpStatusCode.OK);

    private static IEnumerable<int> Sorteadas(System.Text.Json.JsonElement conferencia) => conferencia.GetProperty("resultado").GetProperty("dezenas").Inteiros();

    [Fact]
    public async Task Resultado_digitado_so_vale_no_proprio_bolao()
    {
        var (golpista, vitima) = (await Cenarios.TurmaAsync(api), await Cenarios.TurmaAsync(api));
        const int concurso = 77_777;
        var (bolaoDoGolpista, bolaoDaVitima) = (await BolaoDoConcursoAsync(golpista, concurso), await BolaoDoConcursoAsync(vitima, concurso));

        Assert.Equal("regra_de_negocio", await (await DigitarAsync(golpista.Dono, bolaoDoGolpista, 1, 2, 3, 4, 5, 6)).Codigo(HttpStatusCode.UnprocessableEntity));
        api.Relogio.Advance(TimeSpan.FromDays(3));
        await (await DigitarAsync(golpista.Dono, bolaoDoGolpista, 1, 2, 3, 4, 5, 6)).Json(HttpStatusCode.OK);

        Assert.Equal("resultado_indisponivel", await (await vitima.Dono.Http.GetAsync($"/pools/{bolaoDaVitima}/check")).Codigo(HttpStatusCode.NotFound));
        Assert.Equal("resultado_indisponivel", await (await api.NovoCliente().GetAsync($"/draws/megasena/{concurso}")).Codigo(HttpStatusCode.NotFound));
        await (await DigitarAsync(vitima.Dono, bolaoDaVitima, 7, 8, 9, 10, 11, 12)).Json(HttpStatusCode.OK);
        Assert.Equal([7, 8, 9, 10, 11, 12], Sorteadas(await ConferirAsync(vitima.Dono, bolaoDaVitima)));
        Assert.Equal([1, 2, 3, 4, 5, 6], Sorteadas(await ConferirAsync(golpista.Dono, bolaoDoGolpista)));
    }

    [Fact]
    public async Task Com_o_resultado_conhecido_ninguem_mexe_nos_jogos()
    {
        var (turmaA, turmaB) = (await Cenarios.TurmaAsync(api), await Cenarios.TurmaAsync(api));
        const int concurso = 88_006;
        var bolaoA = await BolaoDoConcursoAsync(turmaA, concurso);
        var bolaoB = await BolaoDoConcursoAsync(turmaB, concurso);
        var ana = await Cenarios.EntrarAsync(turmaB.Dono, bolaoB);
        var jogo = (await Cenarios.JogarAsync(turmaB.Dono, bolaoB, 1, 2, 3, 4, 5, 6)).Id();
        var outroBolao = await BolaoDoConcursoAsync(turmaB, 88_007);
        await Cenarios.EntrarAsync(turmaB.Dono, outroBolao);
        var deFora = (await Cenarios.JogarAsync(turmaB.Dono, outroBolao, 10, 20, 30, 40, 50, 60)).Id();

        // A outra turma buscou o resultado enquanto o prazo da turma B ainda corre.
        api.Caixa.Sortear(concurso, 10, 20, 30, 40, 50, 60);
        Assert.Equal("Encontrado", await BuscarAsync(turmaA.Dono, bolaoA));

        var http = turmaB.Dono.Http;
        var vencedor = new { dezenas = new[] { 10, 20, 30, 40, 50, 60 } };
        var planilha = new MultipartFormDataContent { { new ByteArrayContent("10-20-30-40-50-60"u8.ToArray()), "arquivo", "jogos.csv" } };
        foreach (var tentativa in new[]
        {
            await http.PostAsJsonAsync($"/pools/{bolaoB}/games", vencedor),
            await http.PutAsJsonAsync($"/pools/{bolaoB}/games/{jogo}", vencedor),
            await http.DeleteAsync($"/pools/{bolaoB}/games/{jogo}"),
            await http.PostAsJsonAsync($"/pools/{bolaoB}/games/import", new { jogoIds = new[] { deFora } }),
            await http.PostAsJsonAsync($"/pools/{bolaoB}/games/batch", new { jogos = new[] { new { linha = 1, participacaoId = ana, vencedor.dezenas } } }),
            await http.PostAsync($"/pools/{bolaoB}/games/spreadsheet", planilha),
        })
            Assert.Equal("concurso_sorteado", await tentativa.Codigo(HttpStatusCode.UnprocessableEntity));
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
        api.Relogio.Advance(TimeSpan.FromDays(3));
        await (await DigitarAsync(turmaA.Dono, bolaoA, 1, 2, 3, 4, 5, 6)).Json(HttpStatusCode.OK);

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
        api.Relogio.Advance(TimeSpan.FromDays(3));

        api.Caixa.Concursos[concurso] = new(
            Bolao.Infra.Resultados.SituacaoDaConsulta.Encontrado, [1, 2, 3, 4, 5, 6], new DateOnly(2030, 1, 1), Bolao.Domain.Resultados.FonteDoResultado.Reserva);
        Assert.Equal("Encontrado", await BuscarAsync(turmaA.Dono, bolaoA));

        var daReserva = await ConferirAsync(turmaB.Dono, bolaoB);
        Assert.Equal("Reserva", daReserva.GetProperty("resultado").GetProperty("fonte").GetString());
        Assert.True(daReserva.GetProperty("possoCorrigir").GetBoolean());
        Assert.False(daReserva.GetProperty("possoLimpar").GetBoolean());

        await (await turmaB.Dono.Http.PutAsJsonAsync($"/pools/{bolaoB}/result", new { dezenas = new[] { 1, 2, 3, 4, 5, 7 } })).Json(HttpStatusCode.OK);
        Assert.Equal("CorrecaoMantida", await BuscarAsync(turmaB.Dono, bolaoB));
        Assert.Equal([1, 2, 3, 4, 5, 7], Sorteadas(await ConferirAsync(turmaB.Dono, bolaoB)));
        // A correção é de um bolão só.
        Assert.Equal([1, 2, 3, 4, 5, 6], Sorteadas(await ConferirAsync(turmaA.Dono, bolaoA)));

        api.Caixa.Sortear(concurso, 1, 2, 3, 4, 5, 8);
        Assert.Equal("Encontrado", await BuscarAsync(turmaA.Dono, bolaoA));
        Assert.Equal("Api", (await ConferirAsync(turmaB.Dono, bolaoB)).GetProperty("resultado").GetProperty("fonte").GetString());
    }

    [Fact]
    public async Task Organizador_corrige_e_limpa_o_digitado_no_bolao()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        Cenarios.EncerrarJogos(api);
        await (await DigitarAsync(turma.Dono, bolaoId, 1, 2, 3, 4, 5, 6)).Json(HttpStatusCode.OK);
        Assert.Equal("sem_permissao", await (await turma.Membro.Http.DeleteAsync($"/pools/{bolaoId}/result")).Codigo(HttpStatusCode.Forbidden));
        Assert.False((await ConferirAsync(turma.Membro, bolaoId)).GetProperty("possoLimpar").GetBoolean());

        await (await turma.Dono.Http.PatchAsJsonAsync($"/pools/{bolaoId}/members/{turma.Membro.Id}", new { papel = "Admin" })).Json(HttpStatusCode.NoContent);
        await (await DigitarAsync(turma.Membro, bolaoId, 1, 2, 3, 4, 5, 7)).Json(HttpStatusCode.OK);
        var corrigido = await ConferirAsync(turma.Membro, bolaoId);
        Assert.Equal([1, 2, 3, 4, 5, 7], Sorteadas(corrigido));
        Assert.True(corrigido.GetProperty("possoLimpar").GetBoolean());

        // Limpar de novo não é erro.
        await (await turma.Membro.Http.DeleteAsync($"/pools/{bolaoId}/result")).Json(HttpStatusCode.NoContent);
        await (await turma.Dono.Http.DeleteAsync($"/pools/{bolaoId}/result")).Json(HttpStatusCode.NoContent);
        Assert.Equal("resultado_indisponivel", await (await turma.Dono.Http.GetAsync($"/pools/{bolaoId}/check")).Codigo(HttpStatusCode.NotFound));
    }

    [Fact]
    public async Task Resultado_invalido_e_recusado()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);

        Cenarios.EncerrarJogos(api);
        var resposta = await DigitarAsync(turma.Dono, bolaoId, 1, 2, 3, 4, 5);

        Assert.Equal("regra_de_negocio", await resposta.Codigo(HttpStatusCode.UnprocessableEntity));
    }

    [Fact]
    public async Task Loteria_desconhecida_em_draws_e_404()
    {
        Assert.Equal("nao_encontrado", await (await api.NovoCliente().GetAsync("/draws/lotofacil/1")).Codigo(HttpStatusCode.NotFound));
    }
}
