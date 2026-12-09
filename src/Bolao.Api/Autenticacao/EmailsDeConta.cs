using System.Net;
using System.Text;
using Bolao.Api.Comum;
using Bolao.Infra.Email;
using Bolao.Infra.Identidade;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

namespace Bolao.Api.Autenticacao;

/// <summary>E-mails de confirmação e de redefinição de senha, com links para o front.</summary>
public sealed class EmailsDeConta(
    UserManager<Usuario> usuarios, IEnviadorDeEmail enviador, IntervaloEntreEmails intervalo,
    IOptions<OpcoesDoApp> app, IOptions<DataProtectionTokenProviderOptions> tokens)
{
    public async Task EnviarConfirmacaoAsync(Usuario usuario, CancellationToken ct)
    {
        if (!intervalo.Reservar(usuario.Id, "confirmacao"))
            return;

        var link = Link("confirmar-email", usuario, await usuarios.GenerateEmailConfirmationTokenAsync(usuario));
        await enviador.EnviarAsync(Montar(
            usuario,
            assunto: "Confirme seu e-mail no Bolão Mega",
            titulo: "Falta só confirmar seu e-mail",
            pedido: "Para ativar sua conta e entrar nos bolões, confirme seu e-mail.",
            botao: "Confirmar meu e-mail",
            link,
            ressalva: "Se você não criou esta conta, ignore este e-mail."), ct);
    }

    public async Task EnviarRedefinicaoDeSenhaAsync(Usuario usuario, CancellationToken ct)
    {
        if (!intervalo.Reservar(usuario.Id, "senha"))
            return;

        var link = Link("redefinir-senha", usuario, await usuarios.GeneratePasswordResetTokenAsync(usuario));
        await enviador.EnviarAsync(Montar(
            usuario,
            assunto: "Redefinição de senha do Bolão Mega",
            titulo: "Vamos criar uma nova senha",
            pedido: "Recebemos um pedido para trocar a senha da sua conta.",
            botao: "Criar nova senha",
            link,
            ressalva: "Se você não pediu isso, ignore este e-mail; sua senha continua a mesma."), ct);
    }

    private string Link(string pagina, Usuario usuario, string token) =>
        $"{app.Value.UrlDoFront.TrimEnd('/')}/{pagina}?usuarioId={usuario.Id}&token={Codificar(token)}";

    private MensagemDeEmail Montar(Usuario usuario, string assunto, string titulo, string pedido, string botao, string link, string ressalva)
    {
        var saudacao = PrimeiroNome(usuario.Nome) is { } nome ? $"Olá, {nome}!" : "Olá!";
        var validade = $"O link vale por {tokens.Value.TokenLifespan.TotalHours:0} horas.";
        var texto = $"{saudacao}\n\n{pedido}\n\n{botao}:\n{link}\n\n{validade}\n\n{ressalva}";

        // Estilo inline e tabela: é o que Gmail e Outlook respeitam.
        var html = $"""
            <!doctype html>
            <html lang="pt-BR">
            <head><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>{Html(assunto)}</title></head>
            <body style="margin:0;background:#f6f1e4;font-family:Helvetica,Arial,sans-serif;color:#1d241f">
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0"><tr><td align="center" style="padding:32px 16px">
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:480px;background:#fffdf7;border:1px solid #e6dfcd;border-radius:16px">
            <tr><td style="padding:28px 28px 20px;border-bottom:2px dashed #e6dfcd;font-size:22px;font-weight:bold">bolão<span style="color:#11834a">mega</span></td></tr>
            <tr><td style="padding:24px 28px 28px;font-size:16px;line-height:1.5">
            <h1 style="margin:0 0 12px;font-size:20px">{Html(titulo)}</h1>
            <p style="margin:0 0 20px">{Html(saudacao)} {Html(pedido)}</p>
            <a href="{Html(link)}" style="display:inline-block;background:#11834a;color:#ffffff;text-decoration:none;font-weight:bold;padding:14px 24px;border-radius:12px">{Html(botao)}</a>
            <p style="margin:20px 0 0;font-size:13px;color:#6b6f66">{Html(validade)} Se o botão não abrir, copie este endereço no navegador:<br><span style="word-break:break-all">{Html(link)}</span></p>
            <p style="margin:16px 0 0;font-size:13px;color:#6b6f66">{Html(ressalva)}</p>
            </td></tr></table></td></tr></table>
            </body></html>
            """;
        return new MensagemDeEmail(usuario.Email!, assunto, texto, html);
    }

    /// <summary>
    /// Quem se cadastra escolhe o nome e pode usar o e-mail de outra pessoa: só entra na mensagem o que parece
    /// nome mesmo, para o app não virar um jeito de mandar link ou propaganda para terceiros.
    /// </summary>
    private static string? PrimeiroNome(string nome)
    {
        var primeiro = nome.Split((char[]?)null, 2, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        return primeiro is { Length: <= 30 } && primeiro.All(c => char.IsLetter(c) || c is '-' or '\'') ? primeiro : null;
    }

    private static string Html(string texto) => WebUtility.HtmlEncode(texto);

    /// <summary>Tokens do Identity têm caracteres que não podem ir crus numa URL.</summary>
    public static string Codificar(string token) => WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

    public static string? Decodificar(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return null;
        try
        {
            return Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token));
        }
        catch (FormatException)
        {
            return null;
        }
    }
}
