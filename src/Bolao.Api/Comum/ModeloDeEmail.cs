using System.Net;
using System.Text.RegularExpressions;
using Bolao.Infra.Email;

namespace Bolao.Api.Comum;

/// <summary>O visual de todos os e-mails do app: um título, um pedido e um botão. Sempre com texto puro e HTML.</summary>
/// <param name="Nome">Nome completo de quem recebe, se conhecido.</param>
public sealed record ModeloDeEmail(
    string Para, string? Nome, string Assunto, string Titulo, string Pedido, string Botao, string Link, string Validade, string Ressalva)
{
    public MensagemDeEmail Montar()
    {
        var saudacao = NomeEmEmail.Primeiro(Nome) is { } nome ? $"Olá, {nome}!" : "Olá!";
        var texto = $"{saudacao}\n\n{Pedido}\n\n{Botao}:\n{Link}\n\n{Validade}\n\n{Ressalva}";

        // Estilo inline e tabela: é o que Gmail e Outlook respeitam.
        var html = $"""
            <!doctype html>
            <html lang="pt-BR">
            <head><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>{Html(Assunto)}</title></head>
            <body style="margin:0;background:#f6f1e4;font-family:Helvetica,Arial,sans-serif;color:#1d241f">
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0"><tr><td align="center" style="padding:32px 16px">
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:480px;background:#fffdf7;border:1px solid #e6dfcd;border-radius:16px">
            <tr><td style="padding:28px 28px 20px;border-bottom:2px dashed #e6dfcd;font-size:22px;font-weight:bold">bolão<span style="color:#11834a">mega</span></td></tr>
            <tr><td style="padding:24px 28px 28px;font-size:16px;line-height:1.5">
            <h1 style="margin:0 0 12px;font-size:20px">{Html(Titulo)}</h1>
            <p style="margin:0 0 20px">{Html(saudacao)} {Html(Pedido)}</p>
            <a href="{Html(Link)}" style="display:inline-block;background:#11834a;color:#ffffff;text-decoration:none;font-weight:bold;padding:14px 24px;border-radius:12px">{Html(Botao)}</a>
            <p style="margin:20px 0 0;font-size:13px;color:#6b6f66">{Html(Validade)} Se o botão não abrir, copie este endereço no navegador:<br><span style="word-break:break-all">{Html(Link)}</span></p>
            <p style="margin:16px 0 0;font-size:13px;color:#6b6f66">{Html(Ressalva)}</p>
            </td></tr></table></td></tr></table>
            </body></html>
            """;
        return new MensagemDeEmail(Para, Assunto, texto, html);
    }

    private static string Html(string texto) => WebUtility.HtmlEncode(texto);
}

/// <summary>
/// Nomes são texto livre de um usuário e o e-mail pode ir para outra pessoa: só entra na mensagem o que parece
/// nome mesmo, para o app não virar um jeito de mandar link ou propaganda para terceiros.
/// </summary>
public static partial class NomeEmEmail
{
    [GeneratedRegex(@"^[\p{L}\p{N} '’\-!,()#ºª&+]{1,60}$")]
    private static partial Regex ParecidoComTitulo();

    public static string? Primeiro(string? nome)
    {
        var primeiro = nome?.Split((char[]?)null, 2, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        return primeiro is { Length: <= 30 } && primeiro.All(c => char.IsLetter(c) || c is '-' or '\'') ? primeiro : null;
    }

    /// <summary>Nome de bolão sem ponto, barra, dois-pontos ou arroba, ou seja, sem endereço.</summary>
    public static string? DeBolao(string nome) => ParecidoComTitulo().IsMatch(nome) ? nome : null;
}
