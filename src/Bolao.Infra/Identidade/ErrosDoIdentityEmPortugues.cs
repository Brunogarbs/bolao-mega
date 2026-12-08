using Microsoft.AspNetCore.Identity;

namespace Bolao.Infra.Identidade;

/// <summary>Mensagens do Identity em português (vão direto para o formulário do front).</summary>
internal sealed class ErrosDoIdentityEmPortugues : IdentityErrorDescriber
{
    private static IdentityError Erro(string codigo, string mensagem) => new() { Code = codigo, Description = mensagem };

    public override IdentityError DuplicateUserName(string userName) =>
        Erro(nameof(DuplicateUserName), $"O nome de usuário '{userName}' já está em uso.");
    public override IdentityError DuplicateEmail(string email) =>
        Erro(nameof(DuplicateEmail), $"O e-mail '{email}' já está cadastrado.");
    public override IdentityError InvalidUserName(string? userName) =>
        Erro(nameof(InvalidUserName), "O nome de usuário só pode ter letras sem acento, números e os caracteres - . _ @ +.");
    public override IdentityError InvalidEmail(string? email) =>
        Erro(nameof(InvalidEmail), "E-mail inválido.");
    public override IdentityError PasswordTooShort(int length) =>
        Erro(nameof(PasswordTooShort), $"A senha deve ter pelo menos {length} caracteres.");
    public override IdentityError PasswordRequiresDigit() =>
        Erro(nameof(PasswordRequiresDigit), "A senha deve ter pelo menos um número.");
    public override IdentityError PasswordRequiresLower() =>
        Erro(nameof(PasswordRequiresLower), "A senha deve ter pelo menos uma letra minúscula.");
    public override IdentityError PasswordRequiresUpper() =>
        Erro(nameof(PasswordRequiresUpper), "A senha deve ter pelo menos uma letra maiúscula.");
    public override IdentityError PasswordRequiresNonAlphanumeric() =>
        Erro(nameof(PasswordRequiresNonAlphanumeric), "A senha deve ter pelo menos um símbolo.");
    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) =>
        Erro(nameof(PasswordRequiresUniqueChars), $"A senha deve ter pelo menos {uniqueChars} caracteres diferentes.");
    public override IdentityError InvalidToken() =>
        Erro(nameof(InvalidToken), "Link inválido ou expirado.");
    public override IdentityError PasswordMismatch() =>
        Erro(nameof(PasswordMismatch), "Senha incorreta.");
}
