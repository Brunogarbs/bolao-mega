using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Bolao.Api.Tests;

[Collection(ColecaoApi.Nome)]
public class AutenticacaoTests(ApiFixture api)
{
    private static string NovoLogin() => "u" + Guid.NewGuid().ToString("N")[..10];

    [Fact]
    public async Task Cadastro_confirmacao_e_login_dao_acesso_ao_me()
    {
        var usuario = await Usuarios.CriarAsync(api, "Maria");

        var eu = await (await usuario.Http.GetAsync("/me")).Json(HttpStatusCode.OK);

        Assert.Equal(usuario.Id, eu.Id());
        Assert.Equal("Maria", eu.GetProperty("nome").GetString());
        Assert.Equal(usuario.Login, eu.GetProperty("usuario").GetString());
    }

    [Fact]
    public async Task Login_aceita_email_no_lugar_do_usuario()
    {
        var usuario = await Usuarios.CriarAsync(api);

        var resposta = await api.NovoCliente().PostAsJsonAsync("/auth/login", new { login = usuario.Email.ToUpperInvariant(), senha = usuario.Senha });

        var corpo = await resposta.Json(HttpStatusCode.OK);
        Assert.False(string.IsNullOrEmpty(corpo.GetProperty("token").GetString()));
        Assert.True(corpo.GetProperty("expiraEm").GetDateTimeOffset() > DateTimeOffset.UtcNow.AddDays(6));
    }

    [Fact]
    public async Task Login_antes_de_confirmar_o_email_e_recusado()
    {
        var http = api.NovoCliente();
        var login = NovoLogin();
        await (await Usuarios.RegistrarAsync(http, "Sem confirmar", login, login + "@exemplo.com")).Json(HttpStatusCode.Created);

        var resposta = await http.PostAsJsonAsync("/auth/login", new { login, senha = Usuarios.SenhaPadrao });

        Assert.Equal("email_nao_confirmado", await resposta.Codigo(HttpStatusCode.Forbidden));
    }

    [Fact]
    public async Task Senha_errada_e_usuario_inexistente_tem_a_mesma_resposta()
    {
        var usuario = await Usuarios.CriarAsync(api);
        var http = api.NovoCliente();

        var senhaErrada = await http.PostAsJsonAsync("/auth/login", new { login = usuario.Login, senha = "errada-123" });
        var inexistente = await http.PostAsJsonAsync("/auth/login", new { login = NovoLogin(), senha = "errada-123" });

        Assert.Equal("credenciais_invalidas", await senhaErrada.Codigo(HttpStatusCode.Unauthorized));
        Assert.Equal("credenciais_invalidas", await inexistente.Codigo(HttpStatusCode.Unauthorized));
    }

    [Fact]
    public async Task Login_de_conta_inexistente_demora_tanto_quanto_o_de_senha_errada()
    {
        var usuario = await Usuarios.CriarAsync(api);
        var http = api.NovoCliente();
        async Task<double> MenorTempo(string login)
        {
            var tempos = new List<double>();
            for (var i = 0; i < 7; i++)
            {
                var inicio = System.Diagnostics.Stopwatch.GetTimestamp();
                await http.PostAsJsonAsync("/auth/login", new { login, senha = "errada-123" });
                tempos.Add(System.Diagnostics.Stopwatch.GetElapsedTime(inicio).TotalMilliseconds);
            }
            return tempos.Min();
        }

        var existente = await MenorTempo(usuario.Login);
        var inexistente = await MenorTempo(NovoLogin());

        // O cálculo da senha domina o tempo; sem ele a resposta sairia muitas vezes mais rápido.
        Assert.True(inexistente > existente / 2, $"inexistente {inexistente:0.0} ms, existente {existente:0.0} ms");
    }

    [Fact]
    public async Task Conta_e_bloqueada_apos_dez_senhas_erradas_sem_revelar_que_existe()
    {
        var usuario = await Usuarios.CriarAsync(api);
        var http = api.NovoCliente();

        async Task<string> Entrar(string login, string senha)
        {
            var json = await (await http.PostAsJsonAsync("/auth/login", new { login, senha })).Json(HttpStatusCode.Unauthorized);
            return json.GetProperty("codigo").GetString() + json.GetProperty("detail").GetString();
        }
        var inexistente = await Entrar(NovoLogin(), "errada-123");

        for (var i = 0; i < 9; i++)
            Assert.Equal(inexistente, await Entrar(usuario.Login, "errada-123"));
        // Nove erros ainda não bloqueiam, e acertar zera a conta.
        Assert.Equal(HttpStatusCode.OK, (await http.PostAsJsonAsync("/auth/login", new { login = usuario.Login, senha = usuario.Senha })).StatusCode);

        for (var i = 0; i < 10; i++)
            Assert.Equal(inexistente, await Entrar(usuario.Login, "errada-123"));
        // Bloqueada: nem a senha certa muda a resposta, senão daria para continuar testando senhas.
        Assert.Equal(inexistente, await Entrar(usuario.Login, usuario.Senha));

        // Quem recebe o e-mail não fica preso: redefinir a senha libera.
        var (usuarioId, token) = await PedirNovaSenhaAsync(api, http, usuario.Email);
        await (await http.PostAsJsonAsync("/auth/reset-password", new { usuarioId, token, novaSenha = "nova-senha-456" })).Json(HttpStatusCode.NoContent);
        Assert.Equal(HttpStatusCode.OK, (await http.PostAsJsonAsync("/auth/login", new { login = usuario.Login, senha = "nova-senha-456" })).StatusCode);
    }

    [Fact]
    public async Task Usuario_e_email_repetidos_viram_erros_de_campo()
    {
        var existente = await Usuarios.CriarAsync(api);

        var resposta = await Usuarios.RegistrarAsync(api.NovoCliente(), "Outra", existente.Login, existente.Email);

        var erros = (await resposta.Json(HttpStatusCode.BadRequest)).GetProperty("errors");
        Assert.Contains("já está em uso", erros.GetProperty("usuario")[0].GetString());
        Assert.Contains("já está cadastrado", erros.GetProperty("email")[0].GetString());
    }

    [Fact]
    public async Task Nome_de_usuario_repetido_e_recusado_mesmo_com_outras_maiusculas()
    {
        var existente = await Usuarios.CriarAsync(api);

        var resposta = await Usuarios.RegistrarAsync(api.NovoCliente(), "Outra", " " + existente.Login.ToUpperInvariant(), NovoLogin() + "@exemplo.com");

        Assert.Contains("já está em uso", (await resposta.Json(HttpStatusCode.BadRequest)).GetProperty("errors").GetProperty("usuario")[0].GetString());
    }

    [Fact]
    public async Task Cadastros_simultaneos_com_o_mesmo_usuario_criam_um_so()
    {
        var login = NovoLogin();

        var respostas = await Task.WhenAll(Enumerable.Range(0, 6).Select(i =>
            Usuarios.RegistrarAsync(api.NovoCliente(), "Corrida", login, $"{login}{i}@exemplo.com")));

        Assert.Single(respostas, r => r.StatusCode == HttpStatusCode.Created);
        foreach (var recusada in respostas.Where(r => r.StatusCode != HttpStatusCode.Created))
            Assert.True((await recusada.Json(HttpStatusCode.BadRequest)).GetProperty("errors").TryGetProperty("usuario", out _));
    }

    [Fact]
    public async Task Cadastro_com_campos_faltando_ou_senha_curta_e_400()
    {
        var http = api.NovoCliente();

        var faltando = await http.PostAsJsonAsync("/auth/register", new { nome = "Só nome" });
        var senhaCurta = await Usuarios.RegistrarAsync(http, "Curta", NovoLogin(), NovoLogin() + "@exemplo.com", "123");

        var errosFaltando = (await faltando.Json(HttpStatusCode.BadRequest)).GetProperty("errors");
        Assert.True(errosFaltando.TryGetProperty("usuario", out _));
        Assert.True(errosFaltando.TryGetProperty("email", out _));
        Assert.True(errosFaltando.TryGetProperty("senha", out _));
        Assert.Contains("pelo menos 8", (await senhaCurta.Json(HttpStatusCode.BadRequest)).GetProperty("errors").GetProperty("senha")[0].GetString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("isto-nao-e-um-jwt")]
    [InlineData("eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiIxIn0.c2VtLWFzc2luYXR1cmEtdmFsaWRh")]
    public async Task Rotas_protegidas_exigem_token_valido(string? token)
    {
        var http = api.NovoCliente();
        if (token is not null)
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync("/pools")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync("/me")).StatusCode);
    }

    [Fact]
    public async Task Rotas_publicas_nao_exigem_token()
    {
        var http = api.NovoCliente();

        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/health")).StatusCode);
        Assert.Equal("resultado_indisponivel", await (await http.GetAsync("/draws/MegaSena/1")).Codigo(HttpStatusCode.NotFound));
    }

    [Fact]
    public async Task Esqueci_a_senha_e_redefinicao_trocam_a_senha()
    {
        var usuario = await Usuarios.CriarAsync(api);
        var http = api.NovoCliente();

        await (await http.PostAsJsonAsync("/auth/forgot-password", new { email = usuario.Email })).Json(HttpStatusCode.Accepted);
        var (usuarioId, token) = Usuarios.LerLink(api.Emails.Para(usuario.Email).Last().Corpo);
        await (await http.PostAsJsonAsync("/auth/reset-password", new { usuarioId, token, novaSenha = "nova-senha-456" })).Json(HttpStatusCode.NoContent);

        Assert.Equal(HttpStatusCode.Unauthorized, (await http.PostAsJsonAsync("/auth/login", new { login = usuario.Login, senha = usuario.Senha })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await http.PostAsJsonAsync("/auth/login", new { login = usuario.Login, senha = "nova-senha-456" })).StatusCode);

        // O mesmo link não serve duas vezes (o security stamp mudou).
        var deNovo = await http.PostAsJsonAsync("/auth/reset-password", new { usuarioId, token, novaSenha = "outra-senha-789" });
        Assert.Equal("token_invalido", await deNovo.Codigo(HttpStatusCode.BadRequest));
    }

    [Fact]
    public async Task Esqueci_a_senha_de_email_desconhecido_responde_igual_e_nao_envia_nada()
    {
        var email = NovoLogin() + "@exemplo.com";

        await (await api.NovoCliente().PostAsJsonAsync("/auth/forgot-password", new { email })).Json(HttpStatusCode.Accepted);

        Assert.Empty(api.Emails.Para(email));
    }

    [Fact]
    public async Task Confirmacao_com_token_adulterado_e_recusada()
    {
        var http = api.NovoCliente();
        var login = NovoLogin();
        var email = login + "@exemplo.com";
        await (await Usuarios.RegistrarAsync(http, "Teste", login, email)).Json(HttpStatusCode.Created);
        var (usuarioId, _) = Usuarios.LerLink(api.Emails.Para(email).Last().Corpo);

        var resposta = await http.PostAsJsonAsync("/auth/confirm-email", new { usuarioId, token = "dG9rZW4tZmFsc28", senha = Usuarios.SenhaPadrao });

        Assert.Equal("token_invalido", await resposta.Codigo(HttpStatusCode.BadRequest));
    }

    [Theory]
    [InlineData("Maria <b>Silva", "Olá, Maria!")]
    [InlineData("Ganhe-em-www.golpe.com agora", "Olá!")]
    public async Task Email_de_confirmacao_tem_botao_e_so_usa_o_que_parece_nome(string nome, string saudacao)
    {
        var login = NovoLogin();
        var email = login + "@exemplo.com";
        await (await Usuarios.RegistrarAsync(api.NovoCliente(), nome, login, email)).Json(HttpStatusCode.Created);

        var mensagem = Assert.Single(api.Emails.Para(email));
        var (usuarioId, token) = Usuarios.LerLink(mensagem.Corpo);

        Assert.StartsWith(saudacao, mensagem.Corpo);
        Assert.Contains("24 horas", mensagem.Corpo);
        Assert.Contains($"href=\"https://app.teste/confirmar-email?usuarioId={usuarioId}&amp;token={token}\"", mensagem.Html);
        Assert.DoesNotContain("golpe", mensagem.Corpo + mensagem.Html);
        Assert.DoesNotContain("<b>", mensagem.Html);
    }

    [Fact]
    public async Task Reenviar_confirmacao_manda_novo_link_que_funciona()
    {
        var http = api.NovoCliente();
        var login = NovoLogin();
        var email = login + "@exemplo.com";
        await (await Usuarios.RegistrarAsync(http, "Teste", login, email)).Json(HttpStatusCode.Created);

        // Logo depois do cadastro responde igual, mas não manda outro.
        await (await http.PostAsJsonAsync("/auth/resend-confirmation", new { email })).Json(HttpStatusCode.Accepted);
        Assert.Single(api.Emails.Para(email));

        api.Relogio.Advance(TimeSpan.FromMinutes(1));
        await (await http.PostAsJsonAsync("/auth/resend-confirmation", new { email })).Json(HttpStatusCode.Accepted);

        Assert.Equal(2, api.Emails.Para(email).Count);
        var (usuarioId, token) = Usuarios.LerLink(api.Emails.Para(email).Last().Corpo);
        await (await http.PostAsJsonAsync("/auth/confirm-email", new { usuarioId, token, senha = Usuarios.SenhaPadrao })).Json(HttpStatusCode.OK);
        Assert.Equal(HttpStatusCode.OK, (await http.PostAsJsonAsync("/auth/login", new { login, senha = Usuarios.SenhaPadrao })).StatusCode);
    }

    private static async Task<(Guid UsuarioId, string Token)> PedirNovaSenhaAsync(ApiFixture api, HttpClient http, string email)
    {
        await (await http.PostAsJsonAsync("/auth/forgot-password", new { email })).Json(HttpStatusCode.Accepted);
        var mensagem = api.Emails.Para(email).Last();
        Assert.Contains("/redefinir-senha?", mensagem.Corpo);
        return Usuarios.LerLink(mensagem.Corpo);
    }

    [Fact]
    public async Task Trocar_a_senha_derruba_as_sessoes_abertas()
    {
        var usuario = await Usuarios.CriarAsync(api);
        var http = api.NovoCliente();
        Assert.Equal(HttpStatusCode.OK, (await usuario.Http.GetAsync("/me")).StatusCode);

        var (usuarioId, token) = await PedirNovaSenhaAsync(api, http, usuario.Email);
        Assert.Equal(HttpStatusCode.OK, (await usuario.Http.GetAsync("/me")).StatusCode); // só pedir não derruba ninguém
        await (await http.PostAsJsonAsync("/auth/reset-password", new { usuarioId, token, novaSenha = "nova-senha-456" })).Json(HttpStatusCode.NoContent);

        Assert.Equal(HttpStatusCode.Unauthorized, (await usuario.Http.GetAsync("/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await usuario.Http.GetAsync("/pools")).StatusCode);
        var login = await (await http.PostAsJsonAsync("/auth/login", new { login = usuario.Login, senha = "nova-senha-456" })).Json(HttpStatusCode.OK);
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.GetProperty("token").GetString());
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/me")).StatusCode);
    }

    [Fact]
    public async Task Quem_cadastra_o_email_de_outra_pessoa_nao_fica_com_a_conta()
    {
        // O golpista cadastra o e-mail da vítima com uma senha dele.
        var golpista = api.NovoCliente();
        var vitima = api.NovoCliente();
        var login = NovoLogin();
        var email = login + "@exemplo.com";
        await (await Usuarios.RegistrarAsync(golpista, "Golpista", login, email)).Json(HttpStatusCode.Created);
        var (usuarioId, token) = Usuarios.LerLink(api.Emails.Para(email).Last().Corpo);

        // A vítima abre o link, mas não sabe a senha: a conta não é ativada.
        Assert.True((await (await vitima.PostAsJsonAsync("/auth/confirm-email", new { usuarioId, token })).Json(HttpStatusCode.BadRequest))
            .GetProperty("errors").TryGetProperty("senha", out _));
        Assert.True((await (await vitima.PostAsJsonAsync("/auth/confirm-email", new { usuarioId, token, senha = "nao-sei-123" })).Json(HttpStatusCode.BadRequest))
            .GetProperty("errors").TryGetProperty("senha", out _));
        Assert.Equal("email_nao_confirmado",
            await (await golpista.PostAsJsonAsync("/auth/login", new { login, senha = Usuarios.SenhaPadrao })).Codigo(HttpStatusCode.Forbidden));

        // Com "Esqueci a senha" ela assume a conta, já confirmada, e o golpista fica de fora.
        (usuarioId, token) = await PedirNovaSenhaAsync(api, vitima, email);
        await (await vitima.PostAsJsonAsync("/auth/reset-password", new { usuarioId, token, novaSenha = "senha-da-vitima-1" })).Json(HttpStatusCode.NoContent);
        Assert.Equal(HttpStatusCode.OK, (await vitima.PostAsJsonAsync("/auth/login", new { login, senha = "senha-da-vitima-1" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await golpista.PostAsJsonAsync("/auth/login", new { login, senha = Usuarios.SenhaPadrao })).StatusCode);
    }

    [Fact]
    public async Task Confirmar_o_email_devolve_o_usuario_e_pode_repetir()
    {
        var http = api.NovoCliente();
        var login = NovoLogin();
        await (await Usuarios.RegistrarAsync(http, "Teste", login, login + "@exemplo.com")).Json(HttpStatusCode.Created);
        var (usuarioId, token) = Usuarios.LerLink(api.Emails.Para(login + "@exemplo.com").Last().Corpo);

        for (var i = 0; i < 2; i++)
        {
            var corpo = await (await http.PostAsJsonAsync("/auth/confirm-email", new { usuarioId, token, senha = Usuarios.SenhaPadrao })).Json(HttpStatusCode.OK);
            Assert.Equal(login, corpo.GetProperty("usuario").GetString());
        }
    }
}
