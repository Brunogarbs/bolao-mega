using Bolao.Api.Comum;
using Bolao.Api.Jogos;
using Bolao.Domain.Boloes;
using Bolao.Domain.Jogos;
using Bolao.Domain.Loterias;
using Bolao.Domain.Resultados;
using Bolao.Infra.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Bolao.Api.Resultados;

/// <summary>O resultado buscado do concurso e o digitado no próprio bolão. O digitado em outros bolões nunca aparece.</summary>
internal sealed record ResultadoDoBolao(Resultado? Buscado, Resultado? Digitado)
{
    public Resultado? QueVale => Resultado.QueVale(Buscado, Digitado);

    public static Task<ResultadoDoBolao> ObterAsync(BolaoDbContext db, BolaoDoGrupo bolao, CancellationToken ct) =>
        ObterAsync(db, bolao.Id, bolao.Loteria, bolao.Concurso, ct);

    public static async Task<ResultadoDoBolao> ObterAsync(BolaoDbContext db, Guid bolaoId, Loteria loteria, int concurso, CancellationToken ct)
    {
        var resultados = await db.Resultados
            .Where(r => r.Loteria == loteria && r.Concurso == concurso
                && (r.BolaoId == bolaoId || (r.BolaoId == null && r.Fonte != FonteDoResultado.Manual)))
            .ToListAsync(ct);
        return new(resultados.SingleOrDefault(r => r.BolaoId is null), resultados.SingleOrDefault(r => r.BolaoId is not null));
    }

    /// <summary>
    /// Ninguém mexe nos jogos depois do prazo nem com o resultado conhecido, mesmo que o prazo ainda corra.
    /// Toda rota que grava jogo passa por aqui. Nulo = pode mexer.
    /// </summary>
    public static async Task<IResult?> TravaDosJogosAsync(BolaoDbContext db, BolaoDoGrupo bolao, DateTimeOffset agora, CancellationToken ct)
    {
        if (!bolao.AceitaJogos(agora))
            return JogosEndpoints.JogoInvalido([ErroDeJogo.PrazoEncerrado]);
        return (await ObterAsync(db, bolao, ct)).QueVale is not null
            ? Problemas.Regra("concurso_sorteado",
                $"O concurso {bolao.Concurso} já tem resultado, então os jogos não mudam mais. Se o número estiver errado, o organizador corrige em Editar.")
            : null;
    }
}
