using System.Security.Claims;
using Bolao.Api.Autenticacao;
using Bolao.Api.Comum;
using Bolao.Domain.Grupos;
using Bolao.Infra.Persistencia;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Bolao.Api.Boloes;

/// <summary>Convites, papéis e saída das pessoas do bolão.</summary>
public static class PessoasEndpoints
{
    public sealed record CriarConviteRequest(int? ValidadeEmDias);
    public sealed record DefinirPapelRequest(Papel? Papel);

    public sealed record ConviteResponse(string Codigo, string Link, DateTimeOffset ExpiraEm);
    public sealed record ConviteAceitoResponse(Guid BolaoId, string Nome, bool Participando);

    private const int ValidadePadraoDoConviteEmDias = 7;
    private const int ValidadeMaximaDoConviteEmDias = 30;

    public static void MapPessoas(this IEndpointRouteBuilder app)
    {
        var bolao = app.MapGroup("/pools/{id:guid}").WithTags("Pessoas");
        bolao.MapPost("/invites", CriarConvite).UmaGravacaoPorVez();
        bolao.MapPatch("/members/{usuarioId:guid}", DefinirPapel).UmaGravacaoPorVez();
        bolao.MapDelete("/members/{usuarioId:guid}", Remover).UmaGravacaoPorVez();

        app.MapPost("/invites/{codigo}/accept", AceitarConvite).WithTags("Pessoas").UmaGravacaoPorVezNoBolaoDoConvite();
    }

    private static async Task<IResult> CriarConvite(
        Guid id, CriarConviteRequest? req, ClaimsPrincipal principal, BolaoDbContext db, Acesso acesso,
        TimeProvider relogio, IOptions<OpcoesDoApp> app, CancellationToken ct)
    {
        var usuarioId = principal.UsuarioId();
        if (await acesso.BolaoAsync(id, usuarioId, ct) is not { } acessoAoBolao)
            return Acesso.BolaoNaoEncontrado();
        if (!acessoAoBolao.PodeOrganizar)
            return Acesso.SomenteOrganizador();

        var dias = req?.ValidadeEmDias ?? ValidadePadraoDoConviteEmDias;
        if (dias is < 1 or > ValidadeMaximaDoConviteEmDias)
            return new Validacao().Erro("validadeEmDias", $"Deve estar entre 1 e {ValidadeMaximaDoConviteEmDias}.").Resultado();

        var agora = relogio.GetUtcNow();
        var codigo = CodigoDeConvite.Gerar();
        var convite = new Convite(acessoAoBolao.Bolao.GrupoId, codigo, usuarioId, agora, agora.AddDays(dias));
        db.Convites.Add(convite);
        await db.SaveChangesAsync(ct);

        var link = CodigoDeConvite.Link(app.Value, codigo);
        return Results.Created(link, new ConviteResponse(codigo, link, convite.ExpiraEm!.Value));
    }

    /// <summary>Entra no bolão pelo convite (ver <see cref="EntradaNoBolao"/>). Idempotente.</summary>
    private static async Task<IResult> AceitarConvite(
        string codigo, ClaimsPrincipal principal, BolaoDbContext db, TimeProvider relogio, CancellationToken ct)
    {
        var usuarioId = principal.UsuarioId();
        var agora = relogio.GetUtcNow();
        var convite = await db.Convites.AsNoTracking().SingleOrDefaultAsync(c => c.Codigo == codigo, ct);
        var bolao = convite is null || !convite.Valido(agora)
            ? null
            : await db.Boloes.AsNoTracking().SingleOrDefaultAsync(b => b.GrupoId == convite.GrupoId, ct);
        if (bolao is null)
            return Problemas.Erro(StatusCodes.Status404NotFound, "convite_invalido", "Convite inválido ou expirado. Peça um novo link ao organizador.");

        var participando = await EntradaNoBolao.EntrarAsync(db, bolao, usuarioId, agora, ct);
        // Se também tinha pedido para entrar, não há mais o que responder.
        var pedido = await db.PedidosDeEntrada.SingleOrDefaultAsync(
            p => p.GrupoId == bolao.GrupoId && p.UsuarioId == usuarioId && p.Situacao == SituacaoDoPedido.Pendente, ct);
        pedido?.Cancelar(agora);
        await db.SaveChangesAsync(ct);

        return Results.Ok(new ConviteAceitoResponse(bolao.Id, bolao.Nome, participando));
    }

    /// <summary>Só o dono promove ou rebaixa admins.</summary>
    private static async Task<IResult> DefinirPapel(
        Guid id, Guid usuarioId, DefinirPapelRequest req, ClaimsPrincipal principal, BolaoDbContext db, Acesso acesso, CancellationToken ct)
    {
        if (await acesso.BolaoAsync(id, principal.UsuarioId(), ct) is not { } acessoAoBolao)
            return Acesso.BolaoNaoEncontrado();
        if (acessoAoBolao.Papel != Papel.Dono)
            return Problemas.SemPermissao("Somente o dono do bolão define admins.");
        if (req.Papel is null)
            return new Validacao().Erro("papel", "Obrigatório.").Resultado();

        var grupo = await db.Grupos.Include(g => g.Membros).SingleAsync(g => g.Id == acessoAoBolao.Bolao.GrupoId, ct);
        grupo.DefinirPapel(usuarioId, req.Papel.Value);
        await db.SaveChangesAsync(ct);

        return Results.NoContent();
    }

    /// <summary>
    /// Sai do bolão (o próprio) ou tira alguém (organizador), com a participação e os jogos. Ao tirar alguém, os
    /// links de convite abertos deixam de valer, senão a pessoa voltaria pelo link que já tem.
    /// </summary>
    private static async Task<IResult> Remover(
        Guid id, Guid usuarioId, ClaimsPrincipal principal, BolaoDbContext db, Acesso acesso, TimeProvider relogio, CancellationToken ct)
    {
        var quemRemove = principal.UsuarioId();
        if (await acesso.BolaoAsync(id, quemRemove, ct) is not { } acessoAoBolao)
            return Acesso.BolaoNaoEncontrado();
        var bolao = acessoAoBolao.Bolao;
        var saindo = quemRemove == usuarioId;

        var grupo = await db.Grupos.Include(g => g.Membros).SingleAsync(g => g.Id == bolao.GrupoId, ct);
        if (!saindo && !acessoAoBolao.PodeOrganizar)
            return Acesso.SomenteOrganizador();
        if (!grupo.EhMembro(usuarioId))
            return Problemas.NaoEncontrado("Esta pessoa não está mais no bolão.");
        if (!grupo.PodeRemover(quemRemove, usuarioId))
            return Problemas.SemPermissao("Só quem criou o bolão pode remover um admin, e quem criou não pode ser removido.");

        var agora = relogio.GetUtcNow();
        grupo.RemoverMembro(usuarioId);
        if (await db.Participacoes.SingleOrDefaultAsync(p => p.BolaoId == id && p.UsuarioId == usuarioId, ct) is { } participacao)
        {
            bolao.GarantirQuePodeSair(participacao, await db.Jogos.AnyAsync(j => j.ParticipacaoId == participacao.Id, ct), agora);
            db.Participacoes.Remove(participacao);
        }

        // O convite feito a quem sai voltaria a aparecer na tela inicial dela.
        var convites = await db.Convites
            .Where(c => c.GrupoId == bolao.GrupoId && c.RevogadoEm == null && (c.ConvidadoId == usuarioId || (!saindo && c.ConvidadoId == null)))
            .ToListAsync(ct);
        foreach (var convite in convites)
            convite.Revogar(agora);
        await db.SaveChangesAsync(ct);

        return Results.NoContent();
    }
}
