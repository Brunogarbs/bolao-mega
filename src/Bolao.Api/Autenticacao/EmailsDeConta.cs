using System.Text;
using Bolao.Api.Comum;
using Bolao.Infra.Email;
using Bolao.Infra.Identidade;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

namespace Bolao.Api.Autenticacao;

/// <summary>E-mails de confirmação e de redefinição de senha, com links para o front.</summary>
public sealed class EmailsDeConta(UserManager<Usuario> usuarios, IEnviadorDeEmail enviador, IOptions<OpcoesDoApp> app)
{
    public async Task EnviarConfirmacaoAsync(Usuario usuario, CancellationToken ct)
    {
        var token = Codificar(await usuarios.GenerateEmailConfirmationTokenAsync(usuario));
        var link = $"{app.Value.UrlDoFront.TrimEnd('/')}/confirmar-email?usuarioId={usuario.Id}&token={token}";

        await enviador.EnviarAsync(new MensagemDeEmail(
            usuario.Email!,
            "Confirme seu e-mail no Bolão Mega",
            $"Olá, {usuario.Nome}!\n\nPara ativar sua conta, abra o link abaixo:\n{link}\n\nSe você não criou esta conta, ignore este e-mail."), ct);
    }

    public async Task EnviarRedefinicaoDeSenhaAsync(Usuario usuario, CancellationToken ct)
    {
        var token = Codificar(await usuarios.GeneratePasswordResetTokenAsync(usuario));
        var link = $"{app.Value.UrlDoFront.TrimEnd('/')}/redefinir-senha?usuarioId={usuario.Id}&token={token}";

        await enviador.EnviarAsync(new MensagemDeEmail(
            usuario.Email!,
            "Redefinição de senha do Bolão Mega",
            $"Olá, {usuario.Nome}!\n\nPara criar uma nova senha, abra o link abaixo:\n{link}\n\nSe você não pediu isso, ignore este e-mail; sua senha continua a mesma."), ct);
    }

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
