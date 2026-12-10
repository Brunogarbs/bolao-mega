using System.Net;
using System.Net.Http.Json;
using Bolao.Api.Comum;
using Bolao.Domain.Boloes;
using Bolao.Infra.Persistencia;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Bolao.Api.Tests;

/// <summary>Pedidos ao mesmo tempo no mesmo bolão, e o mesmo envio repetido.</summary>
[Collection(ColecaoApi.Nome)]
public class SimultaneosTests(ApiFixture api)
{
    [Fact]
    public void Toda_rota_que_grava_no_bolao_tem_a_trava()
    {
        // Só lê o arquivo; e consulta serviço externo, que deixaria o bolão parado esperando.
        string[] semTrava = ["/pools/{id:guid}/games/spreadsheet", "/pools/{id:guid}/result/official"];

        var esquecidas = api.Fabrica.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(e => e.RoutePattern.RawText!.StartsWith("/pools/{id:guid}", StringComparison.Ordinal))
            .Where(e => e.Metadata.GetRequiredMetadata<HttpMethodMetadata>().HttpMethods.Any(m => m != "GET"))
            .Where(e => e.Metadata.GetMetadata<TravaDoBolao.Metadado>() is null)
            .Select(e => e.RoutePattern.RawText!.TrimEnd('/'));

        Assert.Equal(semTrava, esquecidas.Order());
    }

    [Fact]
    public async Task Marcar_pago_e_sair_ao_mesmo_tempo_nunca_da_certo_para_os_dois()
    {
        var turma = await Cenarios.TurmaAsync(api);
        for (var i = 0; i < 12; i++)
        {
            var bolaoId = await Cenarios.BolaoAsync(api, turma);
            var participacaoId = await Cenarios.EntrarAsync(turma.Membro, bolaoId);

            var pagar = turma.Dono.Http.PatchAsJsonAsync($"/pools/{bolaoId}/shares/{participacaoId}", new { pago = true });
            var sair = turma.Membro.Http.DeleteAsync($"/pools/{bolaoId}/members/{turma.Membro.Id}");
            await Task.WhenAll(pagar, sair);

            if ((await pagar).StatusCode == HttpStatusCode.OK)
                Assert.Equal("regra_de_negocio", await (await sair).Codigo(HttpStatusCode.UnprocessableEntity));
            else
            {
                Assert.Equal(HttpStatusCode.NotFound, (await pagar).StatusCode);
                Assert.Equal(HttpStatusCode.NoContent, (await sair).StatusCode);
            }
        }
    }

    [Fact]
    public async Task Jogos_ao_mesmo_tempo_entram_todos_com_numeros_seguidos()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);

        var jogos = await Task.WhenAll(Enumerable.Range(7, 12).Select(n => Cenarios.JogarAsync(turma.Membro, bolaoId, 1, 2, 3, 4, 5, n)));

        Assert.Equal(Enumerable.Range(1, 12), jogos.Select(j => j.GetProperty("numero").GetInt32()).Order());
    }

    [Fact]
    public async Task Jogos_ao_mesmo_tempo_nao_passam_do_teto_do_bolao()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        var participacaoId = await Cenarios.EntrarAsync(turma.Membro, bolaoId);
        var quaseCheio = (from a in Enumerable.Range(4, 20) from b in Enumerable.Range(a + 1, 10) from c in Enumerable.Range(b + 1, 15) select new[] { 1, 2, 3, a, b, c })
            .Take(BolaoDoGrupo.MaximoDeJogos - 2).Select((dezenas, i) => new { linha = i + 1, participacaoId, dezenas });
        await (await turma.Membro.Http.PostAsJsonAsync($"/pools/{bolaoId}/games/batch", new { jogos = quaseCheio })).Json(HttpStatusCode.OK);

        var respostas = await Task.WhenAll(Enumerable.Range(50, 8).Select(n =>
            turma.Membro.Http.PostAsJsonAsync($"/pools/{bolaoId}/games", new { dezenas = new[] { 10, 11, 12, 13, 14, n } })));

        Assert.Equal(2, respostas.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(6, respostas.Count(r => r.StatusCode == HttpStatusCode.UnprocessableEntity));
    }

    [Fact]
    public async Task Excluir_a_conta_enquanto_alguem_entra_nao_deixa_o_bolao_sem_dono()
    {
        for (var i = 0; i < 8; i++)
        {
            var turma = await Cenarios.TurmaAsync(api);
            var bolaoId = await CriarBolaoAsync(turma.Dono, Guid.NewGuid());
            var convite = await (await turma.Dono.Http.PostAsync($"/pools/{bolaoId}/invites", null)).Json(HttpStatusCode.Created);

            var entrar = turma.Membro.Http.PostAsync($"/invites/{convite.GetProperty("codigo").GetString()}/accept", null);
            var excluir = turma.Dono.Http.PostAsJsonAsync("/me/delete", new { senha = turma.Dono.Senha });
            await Task.WhenAll(entrar, excluir);

            if ((await entrar).StatusCode == HttpStatusCode.OK)
                Assert.Equal("conta_com_boloes", await (await excluir).Codigo(HttpStatusCode.UnprocessableEntity));
            else
            {
                Assert.Equal("convite_invalido", await (await entrar).Codigo(HttpStatusCode.NotFound));
                Assert.Equal(HttpStatusCode.NoContent, (await excluir).StatusCode);
            }
        }
    }

    [Fact]
    public async Task O_mesmo_envio_repetido_cria_um_bolao_so()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var chave = Guid.NewGuid();

        var ids = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => CriarBolaoAsync(turma.Dono, chave)));

        Assert.Single(ids.Distinct());
        Assert.Equal(1, (await (await turma.Dono.Http.GetAsync("/pools")).Json(HttpStatusCode.OK)).GetArrayLength());
        // A chave é de cada pessoa, e outro envio cria outro bolão.
        Assert.NotEqual(ids[0], await CriarBolaoAsync(turma.Membro, chave));
        Assert.NotEqual(ids[0], await CriarBolaoAsync(turma.Dono, Guid.NewGuid()));
        Assert.NotEqual(await CriarBolaoAsync(turma.Dono, null), await CriarBolaoAsync(turma.Dono, null));
    }

    [Fact]
    public async Task O_mesmo_bilhete_reenviado_fica_um_so_e_pode_voltar_depois_de_excluido()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        var chave = Guid.NewGuid();
        async Task<Guid> Anexar(Guid? chaveDeEnvio)
        {
            var corpo = new MultipartFormDataContent { { new ByteArrayContent("%PDF-1.7 bilhete"u8.ToArray()), "arquivo", "bilhete.pdf" } };
            if (chaveDeEnvio is not null)
                corpo.Add(new StringContent(chaveDeEnvio.ToString()!), "chaveDeEnvio");
            var resposta = await turma.Dono.Http.PostAsync($"/pools/{bolaoId}/tickets", corpo);
            return (await resposta.Json(resposta.StatusCode == HttpStatusCode.OK ? HttpStatusCode.OK : HttpStatusCode.Created)).Id();
        }

        var ids = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Anexar(chave)));

        Assert.Single(ids.Distinct());
        Assert.Equal(1, await BilhetesAsync(bolaoId));
        await Anexar(null);
        await Anexar(Guid.NewGuid());
        Assert.Equal(3, await BilhetesAsync(bolaoId));

        await (await turma.Dono.Http.DeleteAsync($"/pools/{bolaoId}/tickets/{ids[0]}")).Json(HttpStatusCode.NoContent);
        Assert.NotEqual(ids[0], await Anexar(chave));
    }

    private async Task<Guid> CriarBolaoAsync(UsuarioDeTeste pessoa, Guid? chaveDeEnvio)
    {
        var agora = api.Relogio.GetUtcNow();
        var resposta = await pessoa.Http.PostAsJsonAsync("/pools", new
        {
            nome = "Repetido", loteria = "MegaSena", concurso = 4_100, dezenasPorJogo = 6, valorPorPessoa = 10m,
            prazoParaJogos = agora.AddDays(10), prazoParaPagamento = agora.AddDays(9), chaveDeEnvio,
        });
        return (await resposta.Json(resposta.StatusCode == HttpStatusCode.OK ? HttpStatusCode.OK : HttpStatusCode.Created)).Id();
    }

    private async Task<int> BilhetesAsync(Guid bolaoId)
    {
        using var escopo = api.Fabrica.Services.CreateScope();
        return await escopo.ServiceProvider.GetRequiredService<BolaoDbContext>().Comprovantes.CountAsync(c => c.BolaoId == bolaoId);
    }
}
