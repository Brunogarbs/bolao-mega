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

    public Usuario()
    {
        Id = Guid.CreateVersion7();
        SecurityStamp = Guid.NewGuid().ToString();
    }
}
