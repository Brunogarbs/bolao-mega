namespace Bolao.Api.Comum;

/// <summary>
/// Respostas de erro no formato ProblemDetails (RFC 9457) com um campo "codigo" estável,
/// que o front usa para decidir a mensagem. Códigos em snake_case.
/// </summary>
public static class Problemas
{
    public static IResult Erro(int status, string codigo, string detalhe, IDictionary<string, object?>? extras = null)
    {
        var extensoes = new Dictionary<string, object?> { ["codigo"] = codigo };
        if (extras is not null)
            foreach (var (chave, valor) in extras)
                extensoes[chave] = valor;

        return Results.Problem(detail: detalhe, statusCode: status, extensions: extensoes);
    }

    public static IResult NaoEncontrado(string detalhe = "Recurso não encontrado.") =>
        Erro(StatusCodes.Status404NotFound, "nao_encontrado", detalhe);

    public static IResult SemPermissao(string detalhe = "Você não tem permissão para esta ação.") =>
        Erro(StatusCodes.Status403Forbidden, "sem_permissao", detalhe);

    public static IResult Regra(string codigo, string detalhe) =>
        Erro(StatusCodes.Status422UnprocessableEntity, codigo, detalhe);

    public static IResult Conflito(string codigo, string detalhe) =>
        Erro(StatusCodes.Status409Conflict, codigo, detalhe);
}
