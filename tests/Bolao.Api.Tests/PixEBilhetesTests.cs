using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Bolao.Api.Boloes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Bolao.Api.Tests;

[Collection(ColecaoApi.Nome)]
public class PixEBilhetesTests(ApiFixture api)
{
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3, 4];

    private async Task<(TurmaDeTeste Turma, Guid BolaoId)> PrepararAsync()
    {
        var turma = await Cenarios.TurmaAsync(api);
        return (turma, await Cenarios.BolaoAsync(api, turma));
    }

    private static Task<HttpResponseMessage> DefinirPixAsync(UsuarioDeTeste quem, Guid bolaoId, string tipo = "Celular", string chave = "(11) 98765-4321") =>
        quem.Http.PutAsJsonAsync($"/pools/{bolaoId}/pix", new { tipo, chave, recebedor = "Dona Ana" });

    private static Task<HttpResponseMessage> AnexarAsync(UsuarioDeTeste quem, Guid bolaoId, byte[] conteudo, string nome = "bilhete.jpg")
    {
        var arquivo = new ByteArrayContent(conteudo);
        arquivo.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        return quem.Http.PostAsync($"/pools/{bolaoId}/tickets", new MultipartFormDataContent { { arquivo, "arquivo", nome } });
    }

    private static async Task PromoverAsync(TurmaDeTeste turma, Guid bolaoId) =>
        await (await turma.Dono.Http.PatchAsJsonAsync($"/pools/{bolaoId}/members/{turma.Membro.Id}", new { papel = "Admin" })).Json(HttpStatusCode.NoContent);

    private static async Task<JsonElement[]> ListarAsync(UsuarioDeTeste quem, Guid bolaoId) =>
        [.. (await (await quem.Http.GetAsync($"/pools/{bolaoId}/tickets")).Json(HttpStatusCode.OK)).EnumerateArray()];

    [Fact]
    public async Task Quem_criou_informa_o_pix_e_todos_copiam_o_codigo_com_o_valor()
    {
        var (turma, bolaoId) = await PrepararAsync();
        Assert.Equal("pix_nao_informado", await (await turma.Membro.Http.GetAsync($"/pools/{bolaoId}/pix")).Codigo(HttpStatusCode.NotFound));

        await (await DefinirPixAsync(turma.Dono, bolaoId)).Json(HttpStatusCode.NoContent);

        var pix = await (await turma.Membro.Http.GetAsync($"/pools/{bolaoId}/pix")).Json(HttpStatusCode.OK);
        Assert.Equal(("Celular", "+5511987654321", "Dona Ana", 50m),
            (pix.GetProperty("tipo").GetString(), pix.GetProperty("chave").GetString(), pix.GetProperty("recebedor").GetString(), pix.GetProperty("valor").GetDecimal()));
        Assert.Contains("540550.00", pix.GetProperty("copiaECola").GetString());
        Assert.True((await (await turma.Membro.Http.GetAsync($"/pools/{bolaoId}")).Json(HttpStatusCode.OK)).GetProperty("temPix").GetBoolean());

        await (await turma.Dono.Http.DeleteAsync($"/pools/{bolaoId}/pix")).Json(HttpStatusCode.NoContent);
        await (await turma.Membro.Http.GetAsync($"/pools/{bolaoId}/pix")).Json(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Nem_admin_troca_a_chave_e_quem_e_de_fora_nao_a_ve()
    {
        var (turma, bolaoId) = await PrepararAsync();
        await PromoverAsync(turma, bolaoId);
        await DefinirPixAsync(turma.Dono, bolaoId);

        await (await DefinirPixAsync(turma.Membro, bolaoId, "Email", "desvio@exemplo.com")).Json(HttpStatusCode.Forbidden);
        await (await turma.Membro.Http.DeleteAsync($"/pools/{bolaoId}/pix")).Json(HttpStatusCode.Forbidden);
        await (await (await Usuarios.CriarAsync(api)).Http.GetAsync($"/pools/{bolaoId}/pix")).Json(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Chave_que_nao_combina_com_o_tipo_e_recusada_no_campo()
    {
        var (turma, bolaoId) = await PrepararAsync();

        var erro = await (await DefinirPixAsync(turma.Dono, bolaoId, "Cpf", "11987654321")).Json(HttpStatusCode.BadRequest);

        Assert.True(erro.GetProperty("errors").TryGetProperty("chave", out _));
    }

    [Fact]
    public async Task Organizador_anexa_o_bilhete_e_todos_do_bolao_abrem()
    {
        var (turma, bolaoId) = await PrepararAsync();

        var id = (await (await AnexarAsync(turma.Dono, bolaoId, Jpeg, "../foto do bilhete ção.jpg")).Json(HttpStatusCode.Created)).Id();

        var bilhete = Assert.Single(await ListarAsync(turma.Membro, bolaoId));
        Assert.Equal(("image/jpeg", "Dona Ana", false),
            (bilhete.GetProperty("tipoDeConteudo").GetString(), bilhete.GetProperty("enviadoPor").GetString(), bilhete.GetProperty("possoExcluir").GetBoolean()));
        var aberto = await turma.Membro.Http.GetAsync($"/pools/{bolaoId}/tickets/{id}");
        Assert.Equal((HttpStatusCode.OK, "image/jpeg", "inline"), (aberto.StatusCode, aberto.Content.Headers.ContentType?.MediaType, aberto.Content.Headers.ContentDisposition?.DispositionType));
        Assert.Equal("foto do bilhete ção.jpg", aberto.Content.Headers.ContentDisposition?.FileNameStar);
        Assert.Equal(Jpeg, await aberto.Content.ReadAsByteArrayAsync());

        var estranho = await Usuarios.CriarAsync(api);
        await (await estranho.Http.GetAsync($"/pools/{bolaoId}/tickets/{id}")).Json(HttpStatusCode.NotFound);
        // Nem pelo endereço de outro bolão em que a pessoa está.
        var outro = await Cenarios.BolaoAsync(api, await Cenarios.TurmaAsync(api) with { Membro = estranho });
        await (await estranho.Http.GetAsync($"/pools/{outro}/tickets/{id}")).Json(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Membro_comum_nao_anexa_e_outro_admin_nao_apaga()
    {
        var (turma, bolaoId) = await PrepararAsync();
        await (await AnexarAsync(turma.Membro, bolaoId, Jpeg)).Json(HttpStatusCode.Forbidden);
        var id = (await (await AnexarAsync(turma.Dono, bolaoId, Jpeg)).Json(HttpStatusCode.Created)).Id();
        await PromoverAsync(turma, bolaoId);

        await (await turma.Membro.Http.DeleteAsync($"/pools/{bolaoId}/tickets/{id}")).Json(HttpStatusCode.Forbidden);
        await (await turma.Dono.Http.DeleteAsync($"/pools/{bolaoId}/tickets/{id}")).Json(HttpStatusCode.NoContent);
        Assert.Empty(await ListarAsync(turma.Dono, bolaoId));
    }

    [Fact]
    public async Task So_o_bolao_liberado_na_configuracao_passa_de_20_bilhetes()
    {
        var (turma, liberado) = await PrepararAsync();
        var (outraTurma, comum) = await PrepararAsync();
        await using var fabrica = api.Fabrica.WithWebHostBuilder(host => host.UseSetting($"Bilhetes:MaximoPorBolao:{liberado}", "22"));

        await EncherAsync(turma.Dono, liberado, 22);
        await EncherAsync(outraTurma.Dono, comum, 20);

        async Task EncherAsync(UsuarioDeTeste dono, Guid bolaoId, int maximo)
        {
            using var http = fabrica.CreateClient();
            http.DefaultRequestHeaders.Authorization = dono.Http.DefaultRequestHeaders.Authorization;
            var quem = dono with { Http = http };
            for (var i = 0; i < maximo; i++)
                await (await AnexarAsync(quem, bolaoId, Jpeg)).Json(HttpStatusCode.Created);
            await (await AnexarAsync(quem, bolaoId, Jpeg)).Json(HttpStatusCode.UnprocessableEntity);
        }
    }

    [Fact]
    public void Configuracao_publicada_libera_100_bilhetes_para_o_bolao_da_virada()
    {
        var opcoes = api.Fabrica.Services.GetRequiredService<IOptions<OpcoesDosBilhetes>>().Value;

        Assert.Equal(100, opcoes.MaximoDo(Guid.Parse("01a25c48-4fad-74a1-9c8b-4b736b5a5718")));
        Assert.Equal(20, opcoes.MaximoDo(Guid.NewGuid()));
    }

    [Fact]
    public async Task Arquivo_disfarcado_ou_grande_demais_e_recusado()
    {
        var (turma, bolaoId) = await PrepararAsync();

        await (await AnexarAsync(turma.Dono, bolaoId, "<html><script>alert(1)</script>"u8.ToArray())).Json(HttpStatusCode.UnprocessableEntity);
        await (await AnexarAsync(turma.Dono, bolaoId, [.. Jpeg, .. new byte[4 * 1024 * 1024]])).Json(HttpStatusCode.BadRequest);
        Assert.Empty(await ListarAsync(turma.Dono, bolaoId));
    }

    [Fact]
    public async Task Excluir_o_bolao_leva_os_bilhetes_junto()
    {
        var (turma, bolaoId) = await PrepararAsync();
        await (await AnexarAsync(turma.Dono, bolaoId, Jpeg)).Json(HttpStatusCode.Created);

        await (await turma.Dono.Http.DeleteAsync($"/pools/{bolaoId}")).Json(HttpStatusCode.NoContent);
    }
}
