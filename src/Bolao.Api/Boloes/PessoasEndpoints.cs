using System.Security.Claims;
using System.Security.Cryptography;
using Bolao.Api.Autenticacao;
using Bolao.Api.Comum;
using Bolao.Domain.Grupos;
using Bolao.Domain.Participacoes;
using Bolao.Infra.Persistencia;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Bolao.Api.Boloes;

/// <summary>Convites e papéis das pessoas do bolão.</summary>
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
        bolao.MapPost("/invites", CriarConvite);
        bolao.MapPatch("/members/{usuarioId:guid}", DefinirPapel);

        app.MapPost("/invites/{codigo}/accept", AceitarConvite).WithTags("Pessoas");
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
        // 96 bits aleatórios: impossível de adivinhar, curto o bastante para um link de WhatsApp.
        var codigo = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(12));
        var convite = new Convite(acessoAoBolao.Bolao.GrupoId, codigo, usuarioId, agora, agora.AddDays(dias));
        db.Convites.Add(convite);
        await db.SaveChangesAsync(ct);

        var link = $"{app.Value.UrlDoFront.TrimEnd('/')}/convite/{codigo}";
        return Results.Created(link, new ConviteResponse(codigo, link, convite.ExpiraEm!.Value));
    }

    /// <summary>
    /// Entra no bolão pelo convite, já como participante. Depois do prazo de pagamento a pessoa
    /// só acompanha (vê tudo, mas não joga). Idempotente.
    /// </summary>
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

        var grupo = await db.Grupos.Include(g => g.Membros).SingleAsync(g => g.Id == bolao.GrupoId, ct);
        grupo.AdicionarMembro(usuarioId, agora);

        var participando = await db.Participacoes.AnyAsync(p => p.BolaoId == bolao.Id && p.UsuarioId == usuarioId, ct);
        if (!participando && agora < bolao.PrazoParaPagamento)
        {
            db.Participacoes.Add(new Participacao(bolao.Id, usuarioId, agora));
            participando = true;
        }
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
}
