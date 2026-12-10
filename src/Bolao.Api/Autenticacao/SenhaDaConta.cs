using Bolao.Api.Comum;
using Bolao.Infra.Identidade;
using Microsoft.AspNetCore.Identity;

namespace Bolao.Api.Autenticacao;

/// <summary>Confere a senha de uma conta que a pessoa já provou ser dela (sessão ou link do e-mail). No login, use o próprio login.</summary>
internal static class SenhaDaConta
{
    /// <summary>Conta os erros e respeita o bloqueio. Nulo = senha certa.</summary>
    public static async Task<IResult?> ConferirAsync(UserManager<Usuario> usuarios, Usuario usuario, string senha, string mensagem = "Senha incorreta.")
    {
        if (await usuarios.IsLockedOutAsync(usuario))
            return Problemas.Erro(StatusCodes.Status423Locked, "conta_bloqueada", "Muitas tentativas. Tente de novo em alguns minutos.");
        if (await usuarios.CheckPasswordAsync(usuario, senha))
            return null;

        await usuarios.AccessFailedAsync(usuario);
        return new Validacao().Erro("senha", mensagem).Resultado();
    }
}
