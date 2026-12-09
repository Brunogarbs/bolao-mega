using System.Net.Mail;

namespace Bolao.Domain.Pagamentos;

public enum TipoDeChavePix { Celular, Cpf, Cnpj, Email, Aleatoria }

/// <summary>Chave Pix já no formato do Banco Central. O tipo é informado porque 11 dígitos podem ser CPF ou celular.</summary>
public sealed record ChavePix
{
    public const int TamanhoMaximo = 77;

    public TipoDeChavePix Tipo { get; }
    public string Valor { get; }

    private ChavePix(TipoDeChavePix tipo, string valor) => (Tipo, Valor) = (tipo, valor);

    /// <summary>Aceita a chave com pontuação e espaços. Nulo se não é uma chave válida do tipo informado.</summary>
    public static ChavePix? Ler(TipoDeChavePix tipo, string? texto)
    {
        texto = texto?.Trim() ?? "";
        var valor = tipo switch
        {
            TipoDeChavePix.Celular => LerCelular(texto),
            TipoDeChavePix.Cpf => LerCpf(texto),
            TipoDeChavePix.Cnpj => LerCnpj(texto),
            TipoDeChavePix.Email => LerEmail(texto),
            TipoDeChavePix.Aleatoria => Guid.TryParse(texto, out var id) ? id.ToString("D") : null,
            _ => null,
        };
        return valor is null ? null : new ChavePix(tipo, valor);
    }

    private static string? LerCelular(string texto)
    {
        var digitos = SemPontuacao(texto);
        if (digitos.Length == 13 && digitos.StartsWith("55", StringComparison.Ordinal))
            digitos = digitos[2..];
        return digitos.Length == 11 && SoDigitos(digitos) && DddsInexistentes.IndexOf(digitos[..2], StringComparison.Ordinal) < 0 && digitos[0] != '0' && digitos[1] != '0' && digitos[2] == '9'
            ? "+55" + digitos
            : null;
    }

    /// <summary>Entre 11 e 99, sem contar os terminados em zero, que nunca são DDD.</summary>
    private const string DddsInexistentes = "23 25 26 29 36 39 52 56 57 58 59 72 76 78";

    private static string? LerCpf(string texto)
    {
        var cpf = SemPontuacao(texto);
        if (cpf.Length != 11 || !SoDigitos(cpf) || cpf.Distinct().Count() == 1)
            return null;
        return Digito(cpf[..9], 11) == cpf[9] && Digito(cpf[..10], 11) == cpf[10] ? cpf : null;
    }

    /// <summary>Vale também para o CNPJ com letras (jul/2026): cada caractere pesa o código ASCII menos 48.</summary>
    private static string? LerCnpj(string texto)
    {
        var cnpj = SemPontuacao(texto).ToUpperInvariant();
        if (cnpj.Length != 14 || !cnpj[..12].All(char.IsAsciiLetterOrDigit) || !SoDigitos(cnpj[12..]) || cnpj.Distinct().Count() == 1)
            return null;
        return Digito(cnpj[..12], 9) == cnpj[12] && Digito(cnpj[..13], 9) == cnpj[13] ? cnpj : null;
    }

    private static string? LerEmail(string texto) =>
        texto.Length <= TamanhoMaximo && texto.All(c => c is > ' ' and < (char)127)
        && MailAddress.TryCreate(texto, out var email) && email.Address == texto && email.Host.Contains('.')
            ? texto.ToLowerInvariant()
            : null;

    /// <summary>Dígito verificador em módulo 11: pesos de 2 até <paramref name="pesoMaximo"/>, da direita para a esquerda.</summary>
    private static char Digito(string numero, int pesoMaximo)
    {
        var soma = 0;
        for (var i = 0; i < numero.Length; i++)
            soma += (numero[^(i + 1)] - '0') * (2 + i % (pesoMaximo - 1));
        var resto = soma % 11;
        return (char)('0' + (resto < 2 ? 0 : 11 - resto));
    }

    private static string SemPontuacao(string texto) => string.Concat(texto.Where(c => !char.IsWhiteSpace(c) && !".-/()+".Contains(c)));

    private static bool SoDigitos(string texto) => texto.All(char.IsAsciiDigit);
}
