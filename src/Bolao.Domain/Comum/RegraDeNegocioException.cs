namespace Bolao.Domain.Comum;

/// <summary>
/// Violação de uma regra de negócio que impede a operação de continuar.
/// Erros de validação esperados (ex.: jogo com dezena repetida) não usam exceção:
/// são devolvidos como resultado (ver <see cref="Jogos.ValidacaoDeJogo"/>).
/// </summary>
public sealed class RegraDeNegocioException(string mensagem) : Exception(mensagem);
