using MimeKit;

namespace Bolao.Infra.Email;

public enum SegurancaDoSmtp
{
    /// <summary>Conecta e passa para TLS (porta 587). O padrão de quase todos os provedores.</summary>
    StartTls,

    /// <summary>TLS desde o começo (porta 465).</summary>
    Ssl,

    /// <summary>Sem criptografia: só para a caixa de entrada local de desenvolvimento.</summary>
    Nenhuma,
}

/// <summary>
/// Seção "Email" da configuração. Funciona com qualquer provedor SMTP (Gmail, Brevo, SES, Resend...).
/// A senha nunca vai para o repositório: user-secrets em desenvolvimento, variável Email__Senha em produção.
/// </summary>
public sealed class OpcoesDeEmail
{
    public const string Secao = "Email";

    public string Servidor { get; set; } = "";
    public int Porta { get; set; } = 587;
    public SegurancaDoSmtp Seguranca { get; set; } = SegurancaDoSmtp.StartTls;
    public string Usuario { get; set; } = "";
    public string Senha { get; set; } = "";

    /// <summary>Endereço que aparece como remetente. O provedor precisa autorizar o uso dele.</summary>
    public string Remetente { get; set; } = "";
    public string NomeDoRemetente { get; set; } = "Bolão Mega";

    /// <summary>Entrega através do site em vez de SMTP, para hospedagem que bloqueia SMTP. Ver <see cref="TransportePeloSite"/>.</summary>
    public bool PeloSite { get; set; }

    /// <summary>Não envia: escreve a mensagem no log, inclusive o link com token. Nunca em produção.</summary>
    public bool SomenteLog { get; set; }

    /// <summary>Problema de configuração, ou nulo se estiver tudo certo.</summary>
    internal string? Problema()
    {
        if (SomenteLog || PeloSite)
            return null;
        if (string.IsNullOrWhiteSpace(Servidor))
            return "Email:Servidor não configurado (em produção, use Email__Servidor, Email__Usuario, Email__Senha e Email__Remetente).";
        if (!MailboxAddress.TryParse(Remetente, out _))
            return "Email:Remetente precisa ser um endereço de e-mail válido.";
        if (Porta is <= 0 or > 65535)
            return "Email:Porta inválida.";
        if (string.IsNullOrEmpty(Usuario) != string.IsNullOrEmpty(Senha))
            return "Informe Email:Usuario e Email:Senha juntos, ou nenhum dos dois.";
        if (Seguranca == SegurancaDoSmtp.Nenhuma && !string.IsNullOrEmpty(Senha))
            return "Email:Seguranca não pode ser Nenhuma com usuário e senha: a senha iria sem criptografia.";
        return null;
    }
}
