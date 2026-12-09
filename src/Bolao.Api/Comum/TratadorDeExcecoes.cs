using Bolao.Domain.Comum;
using Bolao.Domain.Jogos;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Bolao.Api.Comum;

/// <summary>Traduz exceções esperadas em ProblemDetails; o resto vira 500 genérico.</summary>
public sealed class TratadorDeExcecoes(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext contexto, Exception excecao, CancellationToken ct)
    {
        (int Status, string Codigo, string Detalhe, object? Erros)? mapeado = excecao switch
        {
            // Corpo malformado (JSON inválido, texto fora de UTF-8, tipo errado): erro do cliente, não 500.
            BadHttpRequestException requisicao =>
                (requisicao.StatusCode, "requisicao_invalida", "A requisição está malformada: confira o JSON e os tipos dos campos.", null),

            RegraDeNegocioException regra =>
                (StatusCodes.Status422UnprocessableEntity, "regra_de_negocio", regra.Message, null),

            // O índice único cobre cadastros simultâneos do mesmo jogo (o validador pega os demais casos).
            DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ix_jogos_bolao_id_chave" } } =>
                (StatusCodes.Status422UnprocessableEntity, "jogo_invalido", "Já existe um jogo com essas dezenas neste bolão.",
                    new[] { nameof(ErroDeJogo.JogoRepetidoNoBolao) }),

            DbUpdateConcurrencyException or DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } } =>
                (StatusCodes.Status409Conflict, "conflito", "Outra operação alterou estes dados ao mesmo tempo. Tente novamente.", null),

            _ => null,
        };

        if (mapeado is not { } erro)
            return false;

        contexto.Response.StatusCode = erro.Status;
        var problema = new Microsoft.AspNetCore.Mvc.ProblemDetails { Status = erro.Status, Detail = erro.Detalhe };
        problema.Extensions["codigo"] = erro.Codigo;
        if (erro.Erros is not null)
            problema.Extensions["erros"] = erro.Erros;

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = contexto,
            ProblemDetails = problema,
            Exception = excecao,
        });
    }
}
