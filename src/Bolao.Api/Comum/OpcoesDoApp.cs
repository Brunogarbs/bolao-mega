namespace Bolao.Api.Comum;

/// <summary>Seção "App" da configuração.</summary>
public sealed class OpcoesDoApp
{
    public const string Secao = "App";

    /// <summary>Endereço do front (PWA), usado nos links de e-mail e de convite.</summary>
    public string UrlDoFront { get; set; } = "http://localhost:3000";
}
