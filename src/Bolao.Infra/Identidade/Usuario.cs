using Microsoft.AspNetCore.Identity;

namespace Bolao.Infra.Identidade;

/// <summary>
/// Conta do usuário (ASP.NET Core Identity). <c>UserName</c> é o nome de usuário único;
/// <c>Email</c> é único e confirmado por link. O domínio referencia o usuário só pelo Id.
/// </summary>
public sealed class Usuario : IdentityUser<Guid>
{
    public const int TamanhoMaximoDoNome = 100;

    public string Nome { get; set; } = null!;

    /// <summary>Quando a pessoa excluiu a conta. A linha fica, sem dados pessoais, por causa dos jogos nos bolões dos outros.</summary>
    public DateTimeOffset? ExcluidaEm { get; private set; }

    public Usuario()
    {
        Id = Guid.CreateVersion7();
        SecurityStamp = Guid.NewGuid().ToString();
    }

    /// <summary>Apaga tudo o que identifica a pessoa e impede qualquer login. O nome de usuário e o e-mail ficam livres.</summary>
    public void Anonimizar(DateTimeOffset agora)
    {
        ExcluidaEm = agora;
        Nome = "Conta excluída";
        UserName = $"excluida-{Id:N}";
        Email = $"{UserName}@conta-excluida.invalid";
        EmailConfirmed = false;
        PhoneNumber = null;
        PasswordHash = null;
        SecurityStamp = Guid.NewGuid().ToString();
    }
}
