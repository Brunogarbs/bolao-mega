using System.Net;
using System.Net.Http.Json;

namespace Bolao.Api.Tests;

[Collection(ColecaoApi.Nome)]
public class ContaTests(ApiFixture api)
{
    private static Task<HttpResponseMessage> ExcluirAsync(UsuarioDeTeste quem, string? senha = null) =>
        quem.Http.PostAsJsonAsync("/me/delete", new { senha = senha ?? quem.Senha });

    [Fact]
    public async Task Excluir_apaga_os_dados_pessoais_e_mantem_os_jogos_no_bolao_dos_outros()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);
        await Cenarios.JogarAsync(turma.Membro, bolaoId, 1, 2, 3, 4, 5, 6);

        await (await ExcluirAsync(turma.Membro)).Json(HttpStatusCode.NoContent);

        var resumo = await (await turma.Dono.Http.GetAsync($"/pools/{bolaoId}")).Json(HttpStatusCode.OK);
        Assert.DoesNotContain("Beto", resumo.ToString());
        Assert.DoesNotContain(turma.Membro.Login, resumo.ToString());
        var jogos = await (await turma.Dono.Http.GetAsync($"/pools/{bolaoId}/games")).Json(HttpStatusCode.OK);
        Assert.Equal("Conta excluída", Assert.Single(jogos.EnumerateArray()).GetProperty("autorNome").GetString());

        // O token antigo para de valer e não dá mais para entrar.
        Assert.Equal(HttpStatusCode.Unauthorized, (await turma.Membro.Http.GetAsync("/me")).StatusCode);
        var login = await api.NovoCliente().PostAsJsonAsync("/auth/login", new { login = turma.Membro.Email, senha = turma.Membro.Senha });
        Assert.Equal("credenciais_invalidas", await login.Codigo(HttpStatusCode.Unauthorized));

        // O usuário e o e-mail ficam livres para um novo cadastro.
        await (await Usuarios.RegistrarAsync(api.NovoCliente(), "Beto", turma.Membro.Login, turma.Membro.Email)).Json(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Quem_criou_bolao_com_mais_gente_precisa_exclui_lo_antes()
    {
        var turma = await Cenarios.TurmaAsync(api);
        var bolaoId = await Cenarios.BolaoAsync(api, turma);

        var recusa = await (await ExcluirAsync(turma.Dono)).Json(HttpStatusCode.UnprocessableEntity);
        Assert.Equal("conta_com_boloes", recusa.GetProperty("codigo").GetString());
        Assert.Contains("Mega de teste", recusa.GetProperty("detail").GetString());

        await (await turma.Dono.Http.DeleteAsync($"/pools/{bolaoId}")).Json(HttpStatusCode.NoContent);
        await (await ExcluirAsync(turma.Dono)).Json(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Bolao_em_que_a_pessoa_esta_sozinha_vai_junto()
    {
        var sozinho = await Usuarios.CriarAsync(api, "Caio");
        var agora = api.Relogio.GetUtcNow();
        await (await sozinho.Http.PostAsJsonAsync("/pools", new
        {
            nome = "Só eu", loteria = "MegaSena", concurso = 4_321, dezenasPorJogo = 6, valorPorPessoa = 10,
            prazoParaJogos = agora.AddDays(2), prazoParaPagamento = agora.AddDays(1),
        })).Json(HttpStatusCode.Created);

        await (await ExcluirAsync(sozinho)).Json(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Senha_errada_nao_exclui()
    {
        var usuario = await Usuarios.CriarAsync(api);

        var resposta = await (await ExcluirAsync(usuario, "errada-123")).Json(HttpStatusCode.BadRequest);

        Assert.True(resposta.GetProperty("errors").TryGetProperty("senha", out _));
        await (await usuario.Http.GetAsync("/me")).Json(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Verificacao_de_vida_e_publica() =>
        Assert.Equal(HttpStatusCode.OK, (await api.NovoCliente().GetAsync("/health/live")).StatusCode);

    [Fact]
    public async Task Limite_por_ip_separa_os_usuarios_do_site_e_ignora_ip_inventado()
    {
        await using var fabrica = api.Fabrica.WithWebHostBuilder(host =>
        {
            host.UseSetting("LimiteDeRequisicoes:AutenticacaoPorMinuto", "2");
            host.UseSetting("App:SegredoDoFront", "segredo-de-teste");
        });
        using var http = fabrica.CreateClient();

        async Task<HttpStatusCode> Tentar(string ip, string segredo)
        {
            using var pedido = new HttpRequestMessage(HttpMethod.Post, "/auth/forgot-password") { Content = JsonContent.Create(new { email = "" }) };
            pedido.Headers.Add("X-Cliente-Ip", ip);
            pedido.Headers.Add("X-Segredo-Do-Front", segredo);
            return (await http.SendAsync(pedido)).StatusCode;
        }

        Assert.Equal(HttpStatusCode.Accepted, await Tentar("203.0.113.1", "segredo-de-teste"));
        Assert.Equal(HttpStatusCode.Accepted, await Tentar("203.0.113.1", "segredo-de-teste"));
        Assert.Equal(HttpStatusCode.TooManyRequests, await Tentar("203.0.113.1", "segredo-de-teste"));
        Assert.Equal(HttpStatusCode.Accepted, await Tentar("203.0.113.2", "segredo-de-teste"));

        // Com o segredo errado, trocar de IP não adianta.
        await Tentar("198.51.100.1", "errado");
        await Tentar("198.51.100.2", "errado");
        Assert.Equal(HttpStatusCode.TooManyRequests, await Tentar("198.51.100.3", "errado"));
    }

    [Fact]
    public async Task Dez_senhas_erradas_ao_excluir_bloqueiam_ate_a_senha_certa()
    {
        var usuario = await Usuarios.CriarAsync(api);

        for (var i = 0; i < 10; i++)
            Assert.True((await (await ExcluirAsync(usuario, "senha-errada-1")).Json(HttpStatusCode.BadRequest)).GetProperty("errors").TryGetProperty("senha", out _));

        Assert.Equal("conta_bloqueada", await (await ExcluirAsync(usuario)).Codigo(HttpStatusCode.Locked));
        await (await usuario.Http.GetAsync("/me")).Json(HttpStatusCode.OK);
    }
}
