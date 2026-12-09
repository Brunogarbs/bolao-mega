using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Bolao.Api.Tests;

[Collection(ColecaoApi.Nome)]
public class ConvitesPorEmailTests(ApiFixture api)
{
    private static Task<HttpResponseMessage> ConvidarAsync(UsuarioDeTeste quem, Guid bolaoId, string destinatario) =>
        quem.Http.PostAsJsonAsync($"/pools/{bolaoId}/invites/email", new { destinatario });

    private static async Task<JsonElement[]> RecebidosAsync(UsuarioDeTeste quem) =>
        [.. (await (await quem.Http.GetAsync("/me/invites")).Json(HttpStatusCode.OK)).EnumerateArray()];

    private static string LerCodigo(string corpo) => Regex.Match(corpo, @"https://app\.teste/convite/([\w-]+)").Groups[1].Value;

    private async Task<(TurmaDeTeste Turma, Guid BolaoId)> PrepararAsync()
    {
        var turma = await Cenarios.TurmaAsync(api);
        return (turma, await Cenarios.BolaoAsync(api, turma));
    }

    [Theory]
    [InlineData("usuario")]
    [InlineData("@usuario")]
    [InlineData("email")]
    public async Task Quem_tem_conta_recebe_por_email_e_no_app_e_entra(string forma)
    {
        var (turma, bolaoId) = await PrepararAsync();
        var caio = await Usuarios.CriarAsync(api, "Caio");
        var destinatario = forma switch { "email" => caio.Email.ToUpperInvariant(), "usuario" => caio.Login, _ => "@" + caio.Login };

        await (await ConvidarAsync(turma.Dono, bolaoId, destinatario)).Json(HttpStatusCode.Accepted);

        var email = api.Emails.Para(caio.Email).Last();
        Assert.Contains("Olá, Caio!", email.Corpo);
        Assert.Contains("Dona chamou você para o bolão “Mega de teste”", email.Corpo);
        Assert.Contains("R$ 50,00", email.Corpo);

        var recebido = Assert.Single(await RecebidosAsync(caio));
        Assert.Equal(("Mega de teste", "Dona Ana"), (recebido.GetProperty("bolao").GetString(), recebido.GetProperty("convidadoPor").GetString()));
        Assert.Equal(LerCodigo(email.Corpo), recebido.GetProperty("codigo").GetString());

        await (await caio.Http.PostAsync($"/invites/{LerCodigo(email.Corpo)}/accept", null)).Json(HttpStatusCode.OK);
        Assert.Empty(await RecebidosAsync(caio));
    }

    [Fact]
    public async Task Email_sem_conta_recebe_o_convite_e_a_resposta_nao_revela_quem_tem()
    {
        var (turma, bolaoId) = await PrepararAsync();
        var novo = $"novo{Guid.NewGuid():N}@exemplo.com";

        var semConta = await ConvidarAsync(turma.Dono, bolaoId, novo);
        var jaNoBolao = await ConvidarAsync(turma.Dono, bolaoId, turma.Membro.Email);

        Assert.Equal((HttpStatusCode.Accepted, HttpStatusCode.Accepted), (semConta.StatusCode, jaNoBolao.StatusCode));
        Assert.Equal(await semConta.Content.ReadAsStringAsync(), await jaNoBolao.Content.ReadAsStringAsync());
        var codigo = LerCodigo(Assert.Single(api.Emails.Para(novo)).Corpo);
        Assert.DoesNotContain(api.Emails.Para(turma.Membro.Email), m => m.Corpo.Contains("/convite/"));

        // O cadastro vindo do convite leva de volta para ele depois de confirmar o e-mail.
        await (await api.NovoCliente().PostAsJsonAsync("/auth/register",
            new { nome = "Novo", usuario = "n" + Guid.NewGuid().ToString("N")[..10], email = novo, senha = Usuarios.SenhaPadrao, convite = codigo })).Json(HttpStatusCode.Created);
        Assert.Contains($"&convite={codigo}", api.Emails.Para(novo).Last().Corpo);
    }

    [Fact]
    public async Task Usuario_inexistente_ou_que_ja_esta_no_bolao_e_avisado()
    {
        var (turma, bolaoId) = await PrepararAsync();

        foreach (var (destinatario, trecho) in new[] { ("ninguem-com-este-nome", "Não encontramos"), (turma.Membro.Login, "já está"), ("a@b@c.com", "Confira"), ("a@x.com,b@x.com", "Confira") })
        {
            var erro = await (await ConvidarAsync(turma.Dono, bolaoId, destinatario)).Json(HttpStatusCode.BadRequest);
            Assert.Contains(trecho, erro.GetProperty("errors").GetProperty("destinatario")[0].GetString());
        }
    }

    [Fact]
    public async Task So_organizador_convida()
    {
        var (turma, bolaoId) = await PrepararAsync();
        var estranho = await Usuarios.CriarAsync(api);

        Assert.Equal("sem_permissao", await (await ConvidarAsync(turma.Membro, bolaoId, estranho.Login)).Codigo(HttpStatusCode.Forbidden));
        Assert.Equal(HttpStatusCode.NotFound, (await ConvidarAsync(estranho, bolaoId, estranho.Login)).StatusCode);
    }

    [Fact]
    public async Task Convite_recusado_some_e_o_link_deixa_de_valer()
    {
        var (turma, bolaoId) = await PrepararAsync();
        var caio = await Usuarios.CriarAsync(api, "Caio");
        await ConvidarAsync(turma.Dono, bolaoId, caio.Login);
        var codigo = Assert.Single(await RecebidosAsync(caio)).GetProperty("codigo").GetString();

        // Outra pessoa não recusa por ele.
        await (await turma.Membro.Http.DeleteAsync($"/me/invites/{bolaoId}")).Json(HttpStatusCode.NoContent);
        Assert.Single(await RecebidosAsync(caio));

        await (await caio.Http.DeleteAsync($"/me/invites/{bolaoId}")).Json(HttpStatusCode.NoContent);
        Assert.Empty(await RecebidosAsync(caio));
        Assert.Equal("convite_invalido", await (await caio.Http.PostAsync($"/invites/{codigo}/accept", null)).Codigo(HttpStatusCode.NotFound));
    }

    [Fact]
    public async Task Repetir_o_convite_espera_um_minuto_e_aparece_uma_vez_so()
    {
        var (turma, bolaoId) = await PrepararAsync();
        var caio = await Usuarios.CriarAsync(api, "Caio");
        await ConvidarAsync(turma.Dono, bolaoId, caio.Login);

        Assert.Equal("convite_recente", await (await ConvidarAsync(turma.Dono, bolaoId, caio.Email)).Codigo(HttpStatusCode.TooManyRequests));
        api.Relogio.Advance(TimeSpan.FromMinutes(1));
        await (await ConvidarAsync(turma.Dono, bolaoId, caio.Email)).Json(HttpStatusCode.Accepted);

        Assert.Single(await RecebidosAsync(caio));
        api.Relogio.Advance(TimeSpan.FromDays(7));
        Assert.Empty(await RecebidosAsync(caio));
    }

    [Fact]
    public async Task Ha_limite_diario_de_convites_por_pessoa()
    {
        var (turma, bolaoId) = await PrepararAsync();
        for (var i = 0; i < 50; i++)
            await (await ConvidarAsync(turma.Dono, bolaoId, $"p{i}-{Guid.NewGuid():N}@exemplo.com")).Json(HttpStatusCode.Accepted);

        Assert.Equal("limite_de_convites", await (await ConvidarAsync(turma.Dono, bolaoId, "mais-um@exemplo.com")).Codigo(HttpStatusCode.UnprocessableEntity));
    }

    [Fact]
    public async Task Nome_de_bolao_com_endereco_nao_vai_no_email()
    {
        var dono = await Usuarios.CriarAsync(api, "http://golpe.teste");
        var agora = api.Relogio.GetUtcNow();
        var bolaoId = (await (await dono.Http.PostAsJsonAsync("/pools", new
        {
            nome = "Ganhe em golpe.teste", loteria = "MegaSena", concurso = 4_322, dezenasPorJogo = 6, valorPorPessoa = 10,
            prazoParaJogos = agora.AddDays(2), prazoParaPagamento = agora.AddDays(1),
        })).Json(HttpStatusCode.Created)).Id();
        var alvo = $"alvo{Guid.NewGuid():N}@exemplo.com";

        await (await ConvidarAsync(dono, bolaoId, alvo)).Json(HttpStatusCode.Accepted);

        var email = Assert.Single(api.Emails.Para(alvo));
        Assert.DoesNotContain("golpe", email.Corpo + email.Html + email.Assunto);
        Assert.Contains("Um amigo chamou você para um bolão", email.Corpo);
    }
}
