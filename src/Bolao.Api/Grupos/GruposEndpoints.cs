using System.Security.Claims;
using System.Security.Cryptography;
using Bolao.Api.Autenticacao;
using Bolao.Api.Comum;
using Bolao.Domain.Grupos;
using Bolao.Domain.Loterias;
using Bolao.Infra.Persistencia;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Bolao.Api.Grupos;

public static class GruposEndpoints
{
    public sealed record CriarGrupoRequest(string? Nome);
    public sealed record CriarConviteRequest(int? ValidadeEmDias);
    public sealed record DefinirPapelRequest(Papel? Papel);

    public sealed record GrupoResumoResponse(Guid Id, string Nome, Papel MeuPapel, int Membros);
    public sealed record MembroResponse(Guid UsuarioId, string Nome, string Usuario, Papel Papel, DateTimeOffset EntrouEm);
    public sealed record BolaoResumoResponse(Guid Id, string Nome, Loteria Loteria, int Concurso, int DezenasPorJogo, decimal ValorPorPessoa, DateTimeOffset PrazoParaJogos);
    public sealed record GrupoResponse(Guid Id, string Nome, Papel MeuPapel, IReadOnlyList<MembroResponse> Membros, IReadOnlyList<BolaoResumoResponse> Boloes);
    public sealed record ConviteResponse(string Codigo, string Link, DateTimeOffset ExpiraEm);
    public sealed record ConviteAceitoResponse(Guid GrupoId, string Nome);

    private const int ValidadePadraoDoConviteEmDias = 7;
    private const int ValidadeMaximaDoConviteEmDias = 30;

    public static void MapGrupos(this IEndpointRouteBuilder app)
    {
        var grupos = app.MapGroup("/groups").WithTags("Grupos");
        grupos.MapGet("", Listar);
        grupos.MapPost("", Criar);
        grupos.MapGet("/{id:guid}", Detalhar);
        grupos.MapPost("/{id:guid}/invites", CriarConvite);
        grupos.MapPatch("/{id:guid}/members/{usuarioId:guid}", DefinirPapel);

        app.MapPost("/invites/{codigo}/accept", AceitarConvite).WithTags("Grupos");
    }

    private static async Task<IResult> Listar(ClaimsPrincipal principal, BolaoDbContext db, CancellationToken ct)
    {
        var usuarioId = principal.UsuarioId();
        var grupos = await db.MembrosDoGrupo
            .Where(m => m.UsuarioId == usuarioId)
            .Join(db.Grupos, m => m.GrupoId, g => g.Id, (m, g) => new { g.Id, g.Nome, m.Papel, Membros = g.Membros.Count })
            .OrderBy(g => g.Nome)
            .ToListAsync(ct);

        return Results.Ok(grupos.Select(g => new GrupoResumoResponse(g.Id, g.Nome, g.Papel, g.Membros)));
    }

    private static async Task<IResult> Criar(
        CriarGrupoRequest req, ClaimsPrincipal principal, BolaoDbContext db, TimeProvider relogio, CancellationToken ct)
    {
        var validacao = new Validacao().Texto("nome", req.Nome, Grupo.TamanhoMaximoDoNome);
        if (!validacao.Valida)
            return validacao.Resultado();

        var grupo = Grupo.Criar(req.Nome!, principal.UsuarioId(), relogio.GetUtcNow());
        db.Grupos.Add(grupo);
        await db.SaveChangesAsync(ct);

        return Results.Created($"/groups/{grupo.Id}", new GrupoResumoResponse(grupo.Id, grupo.Nome, Papel.Dono, 1));
    }

    private static async Task<IResult> Detalhar(
        Guid id, ClaimsPrincipal principal, BolaoDbContext db, Acesso acesso, CancellationToken ct)
    {
        var papel = await acesso.PapelNoGrupoAsync(id, principal.UsuarioId(), ct);
        if (papel is null)
            return Problemas.NaoEncontrado("Grupo não encontrado.");

        var grupo = await db.Grupos.AsNoTracking().SingleAsync(g => g.Id == id, ct);
        var membros = await db.MembrosDoGrupo
            .Where(m => m.GrupoId == id)
            .Join(db.Users, m => m.UsuarioId, u => u.Id, (m, u) => new { u.Id, u.Nome, u.UserName, m.Papel, m.EntrouEm })
            .OrderBy(m => m.Nome)
            .Select(m => new MembroResponse(m.Id, m.Nome, m.UserName!, m.Papel, m.EntrouEm))
            .ToListAsync(ct);
        var boloes = await db.Boloes
            .Where(b => b.GrupoId == id)
            .OrderByDescending(b => b.PrazoParaJogos)
            .Select(b => new BolaoResumoResponse(b.Id, b.Nome, b.Loteria, b.Concurso, b.DezenasPorJogo, b.ValorPorPessoa, b.PrazoParaJogos))
            .ToListAsync(ct);

        return Results.Ok(new GrupoResponse(grupo.Id, grupo.Nome, papel.Value, membros, boloes));
    }

    private static async Task<IResult> CriarConvite(
        Guid id, CriarConviteRequest? req, ClaimsPrincipal principal, BolaoDbContext db, Acesso acesso,
        TimeProvider relogio, IOptions<OpcoesDoApp> app, CancellationToken ct)
    {
        var usuarioId = principal.UsuarioId();
        var papel = await acesso.PapelNoGrupoAsync(id, usuarioId, ct);
        if (papel is null)
            return Problemas.NaoEncontrado("Grupo não encontrado.");
        if (papel is not (Papel.Dono or Papel.Admin))
            return Acesso.SomenteOrganizador();

        var dias = req?.ValidadeEmDias ?? ValidadePadraoDoConviteEmDias;
        if (dias is < 1 or > ValidadeMaximaDoConviteEmDias)
            return new Validacao().Erro("validadeEmDias", $"Deve estar entre 1 e {ValidadeMaximaDoConviteEmDias}.").Resultado();

        var agora = relogio.GetUtcNow();
        // 96 bits aleatórios: impossível de adivinhar, curto o bastante para um link de WhatsApp.
        var codigo = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(12));
        var convite = new Convite(id, codigo, usuarioId, agora, agora.AddDays(dias));
        db.Convites.Add(convite);
        await db.SaveChangesAsync(ct);

        var link = $"{app.Value.UrlDoFront.TrimEnd('/')}/convite/{codigo}";
        return Results.Created(link, new ConviteResponse(codigo, link, convite.ExpiraEm!.Value));
    }

    private static async Task<IResult> AceitarConvite(
        string codigo, ClaimsPrincipal principal, BolaoDbContext db, TimeProvider relogio, CancellationToken ct)
    {
        var agora = relogio.GetUtcNow();
        var convite = await db.Convites.AsNoTracking().SingleOrDefaultAsync(c => c.Codigo == codigo, ct);
        if (convite is null || !convite.Valido(agora))
            return Problemas.Erro(StatusCodes.Status404NotFound, "convite_invalido", "Convite inválido ou expirado. Peça um novo link ao organizador.");

        var grupo = await db.Grupos.Include(g => g.Membros).SingleAsync(g => g.Id == convite.GrupoId, ct);
        grupo.AdicionarMembro(principal.UsuarioId(), agora);
        await db.SaveChangesAsync(ct);

        return Results.Ok(new ConviteAceitoResponse(grupo.Id, grupo.Nome));
    }

    /// <summary>Só o dono promove ou rebaixa admins.</summary>
    private static async Task<IResult> DefinirPapel(
        Guid id, Guid usuarioId, DefinirPapelRequest req, ClaimsPrincipal principal, BolaoDbContext db, Acesso acesso, CancellationToken ct)
    {
        var meuPapel = await acesso.PapelNoGrupoAsync(id, principal.UsuarioId(), ct);
        if (meuPapel is null)
            return Problemas.NaoEncontrado("Grupo não encontrado.");
        if (meuPapel != Papel.Dono)
            return Problemas.SemPermissao("Somente o dono do grupo define admins.");
        if (req.Papel is null)
            return new Validacao().Erro("papel", "Obrigatório.").Resultado();

        var grupo = await db.Grupos.Include(g => g.Membros).SingleAsync(g => g.Id == id, ct);
        grupo.DefinirPapel(usuarioId, req.Papel.Value);
        await db.SaveChangesAsync(ct);

        return Results.NoContent();
    }
}
