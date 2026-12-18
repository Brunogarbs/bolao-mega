using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.WebUtilities;

namespace Bolao.Api.Comum;

public static partial class CodigoDeConvite
{
    /// <summary>Vale para o link e para o convite por e-mail.</summary>
    public const int ValidadeEmDias = 7;

    /// <summary>O link de quem foi cadastrado sem conta é pessoal e pode demorar mais para ser usado.</summary>
    public const int ValidadeDoVinculoEmDias = 30;

    [GeneratedRegex("^[A-Za-z0-9_-]{1,32}$")]
    private static partial Regex Formato();

    /// <summary>96 bits aleatórios: impossível de adivinhar, curto o bastante para um link de WhatsApp.</summary>
    public static string Gerar() => WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(12));

    public static bool Valido(string? codigo) => codigo is not null && Formato().IsMatch(codigo);

    public static string Link(OpcoesDoApp app, string codigo) => $"{app.UrlDoFront.TrimEnd('/')}/convite/{codigo}";
}
