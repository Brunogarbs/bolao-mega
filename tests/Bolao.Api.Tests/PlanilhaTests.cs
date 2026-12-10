using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace Bolao.Api.Tests;

[Collection(ColecaoApi.Nome)]
public class PlanilhaTests(ApiFixture api)
{
    private static Task<HttpResponseMessage> EnviarAsync(UsuarioDeTeste quem, Guid bolaoId, string csv, params (string Campo, string Valor)[] campos)
    {
        var corpo = new MultipartFormDataContent { { new ByteArrayContent(Encoding.UTF8.GetBytes(csv)), "arquivo", "jogos.csv" } };
        foreach (var (campo, valor) in campos)
            corpo.Add(new StringContent(valor), campo);
        return quem.Http.PostAsync($"/pools/{bolaoId}/games/spreadsheet", corpo);
    }

    private static Task<HttpResponseMessage> GravarAsync(UsuarioDeTeste quem, Guid bolaoId, params (int Linha, Guid Participacao, int[] Dezenas)[] jogos) =>
        quem.Http.PostAsJsonAsync($"/pools/{bolaoId}/games/batch",
            new { jogos = jogos.Select(j => new { linha = j.Linha, participacaoId = j.Participacao, dezenas = j.Dezenas }) });

    private static async Task<JsonElement> ListarAsync(UsuarioDeTeste quem, Guid bolaoId) =>
        await (await quem.Http.GetAsync($"/pools/{bolaoId}/games")).Json(HttpStatusCode.OK);

    private static Dictionary<string, JsonElement> Donos(JsonElement previa) =>
        previa.GetProperty("pessoas").EnumerateArray().ToDictionary(p => p.GetProperty("nome").GetString()!, p => p.GetProperty("participacaoId"));

    [Fact]
    public async Task Organizador_ve_a_previa_e_grava_os_jogos_de_cada_pessoa()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        var ana = await Cenarios.EntrarAsync(turma.Dono, bolaoId);
        var beto = await Cenarios.EntrarAsync(turma.Membro, bolaoId);
        await Cenarios.JogarAsync(turma.Membro, bolaoId, 1, 2, 3, 4, 5, 6);

        var previa = await (await EnviarAsync(turma.Dono, bolaoId,
            "Nome;Jogo\nDona Ana;07-08-09-10-11-12\nbeto;1,2,3,4,5,6\nFulano;12 11 10 9 8 7\nBeto;13-14-15")).Json(HttpStatusCode.OK);

        Assert.Equal([1], previa.GetProperty("colunasDasDezenas").Inteiros());
        Assert.Equal(0, previa.GetProperty("colunaDaPessoa").GetInt32());
        var erros = previa.GetProperty("jogos").EnumerateArray().Select(j => string.Join(',', j.GetProperty("erros").Textos()));
        Assert.Equal(["", "JogoRepetidoNoBolao", "JogoRepetidoNaPlanilha", "QuantidadeDeDezenasDiferenteDaModalidade"], erros);
        var donos = Donos(previa);
        Assert.Equal(ana, donos["Dona Ana"].GetGuid());
        Assert.Equal(beto, donos["beto"].GetGuid());
        Assert.Equal(JsonValueKind.Null, donos["Fulano"].ValueKind);
        Assert.Equal(1, (await ListarAsync(turma.Dono, bolaoId)).GetArrayLength()); // a prévia não grava nada

        var gravacao = await GravarAsync(turma.Dono, bolaoId,
            (2, ana, [7, 8, 9, 10, 11, 12]), (4, beto, [12, 11, 10, 9, 8, 7]), (9, beto, [20, 21, 22, 23, 24, 25]));

        Assert.Equal(["", "JogoRepetidoNoBolao", ""],
            (await gravacao.Json(HttpStatusCode.OK)).EnumerateArray().Select(r => string.Join(',', r.GetProperty("erros").Textos())));
        var jogos = (await ListarAsync(turma.Dono, bolaoId)).EnumerateArray().ToArray();
        Assert.Equal([1, 2, 3], jogos.Select(j => j.GetProperty("numero").GetInt32()));
        Assert.Equal(["Beto", "Dona Ana", "Beto"], jogos.Select(j => j.GetProperty("autorNome").GetString()));
    }

    [Fact]
    public async Task Membro_so_importa_os_proprios_jogos()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        var ana = await Cenarios.EntrarAsync(turma.Dono, bolaoId);
        var beto = await Cenarios.EntrarAsync(turma.Membro, bolaoId);

        var donos = Donos(await (await EnviarAsync(turma.Membro, bolaoId, "Nome;Jogo\nDona Ana;1-2-3-4-5-6\nBeto;7-8-9-10-11-12")).Json(HttpStatusCode.OK));
        Assert.Equal(JsonValueKind.Null, donos["Dona Ana"].ValueKind);
        Assert.Equal(beto, donos["Beto"].GetGuid());

        Assert.Equal("sem_permissao", await (await GravarAsync(turma.Membro, bolaoId, (2, ana, [1, 2, 3, 4, 5, 6]))).Codigo(HttpStatusCode.Forbidden));
        await (await GravarAsync(turma.Membro, bolaoId, (3, beto, [7, 8, 9, 10, 11, 12]))).Json(HttpStatusCode.OK);
        Assert.Equal(1, (await ListarAsync(turma.Dono, bolaoId)).GetArrayLength());
    }

    [Fact]
    public async Task Colunas_podem_ser_trocadas_na_mao()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        const string csv = "Antigo;Novo;De\n1-2-3-4-5-6;7-8-9-10-11-12;Beto";

        var automatica = await (await EnviarAsync(turma.Dono, bolaoId, csv)).Json(HttpStatusCode.OK);
        var trocada = await (await EnviarAsync(turma.Dono, bolaoId, csv, ("colunasDasDezenas", "1"), ("colunaDaPessoa", "-1"))).Json(HttpStatusCode.OK);

        Assert.Equal([0], automatica.GetProperty("colunasDasDezenas").Inteiros());
        Assert.Equal(2, automatica.GetProperty("colunaDaPessoa").GetInt32()); // achou pelo nome do participante
        Assert.Equal([7, 8, 9, 10, 11, 12], trocada.GetProperty("jogos")[0].GetProperty("dezenas").Inteiros());
        Assert.Equal(JsonValueKind.Null, trocada.GetProperty("colunaDaPessoa").ValueKind);
        await (await EnviarAsync(turma.Dono, bolaoId, csv, ("colunasDasDezenas", "9"))).Json(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Recusa_arquivo_ruim_quem_e_de_fora_participante_de_outro_bolao_e_prazo_encerrado()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var estranho = await Usuarios.CriarAsync(api, "Caio");
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        var outroBolao = await Cenarios.BolaoAsync(api, turma);
        var betoNoOutro = await Cenarios.EntrarAsync(turma.Membro, outroBolao);

        await (await EnviarAsync(turma.Dono, bolaoId, "PK isto não é um xlsx")).Json(HttpStatusCode.BadRequest);
        await (await EnviarAsync(estranho, bolaoId, "1-2-3-4-5-6")).Json(HttpStatusCode.NotFound);
        Assert.Equal("participante_nao_encontrado",
            await (await GravarAsync(turma.Dono, bolaoId, (1, betoNoOutro, [1, 2, 3, 4, 5, 6]))).Codigo(HttpStatusCode.UnprocessableEntity));

        api.Relogio.Advance(TimeSpan.FromDays(11));
        Assert.Equal("jogo_invalido", await (await EnviarAsync(turma.Dono, bolaoId, "1-2-3-4-5-6")).Codigo(HttpStatusCode.UnprocessableEntity));
    }

    [Fact]
    public async Task Ler_planilha_tem_limite_por_pessoa()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);

        for (var i = 0; i < ApiFixture.PlanilhasPorMinuto; i++)
            await (await EnviarAsync(turma.Membro, bolaoId, "1-2-3-4-5-6")).Json(HttpStatusCode.OK);

        Assert.Equal(HttpStatusCode.TooManyRequests, (await EnviarAsync(turma.Membro, bolaoId, "1-2-3-4-5-6")).StatusCode);
        await Cenarios.EntrarAsync(turma.Dono, bolaoId);
        await (await EnviarAsync(turma.Dono, bolaoId, "1-2-3-4-5-6")).Json(HttpStatusCode.OK);
    }
}
