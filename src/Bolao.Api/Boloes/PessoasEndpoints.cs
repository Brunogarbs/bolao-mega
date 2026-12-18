using System.Security.Claims;
using Bolao.Api.Autenticacao;
using Bolao.Api.Comum;
using Bolao.Domain.Boloes;
using Bolao.Domain.Grupos;
using Bolao.Domain.Importacao;
using Bolao.Domain.Participacoes;
using Bolao.Infra.Persistencia;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Bolao.Api.Boloes;

/// <summary>Convites, papéis e saída das pessoas do bolão.</summary>
public static class PessoasEndpoints
{
    public sealed record DefinirPapelRequest(Papel? Papel);
    public sealed record PessoaSemContaRequest(string? Nome);

    public sealed record ConviteResponse(string Codigo, string Link, DateTimeOffset ExpiraEm);
    public sealed record ConviteAceitoResponse(Guid BolaoId, string Nome);

    public static void MapPessoas(this IEndpointRouteBuilder app)
    {
        var bolao = app.MapGroup("/pools/{id:guid}").WithTags("Pessoas");
        bolao.MapPost("/invites", CriarConvite).UmaGravacaoPorVez();
        bolao.MapPatch("/members/{usuarioId:guid}", DefinirPapel).UmaGravacaoPorVez();
        bolao.MapDelete("/members/{usuarioId:guid}", Remover).UmaGravacaoPorVez();
        bolao.MapPost("/people", CadastrarSemConta).UmaGravacaoPorVez();
        bolao.MapDelete("/people/{participacaoId:guid}", RemoverSemConta).UmaGravacaoPorVez();
        bolao.MapPost("/people/{participacaoId:guid}/link", LinkDoVinculo).UmaGravacaoPorVez();

        app.MapPost("/invites/{codigo}/accept", AceitarConvite).WithTags("Pessoas").UmaGravacaoPorVezNoBolaoDoConvite();
    }

    private static async Task<IResult> CriarConvite(
        Guid id, ClaimsPrincipal principal, BolaoDbContext db, Acesso acesso,
        TimeProvider relogio, IOptions<OpcoesDoApp> app, CancellationToken ct)
    {
        var usuarioId = principal.UsuarioId();
        var (acessoAoBolao, recusa) = await acesso.ParaOrganizarAsync(id, usuarioId, ct);
        if (acessoAoBolao is null)
            return recusa!;

        var agora = relogio.GetUtcNow();
        var codigo = CodigoDeConvite.Gerar();
        var convite = new Convite(acessoAoBolao.Bolao.GrupoId, codigo, usuarioId, agora, agora.AddDays(CodigoDeConvite.ValidadeEmDias));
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
        if (await EntradaNoBolao.PorConviteAsync(db, codigo, usuarioId, agora, ct) is not { } bolao)
            return Problemas.Erro(StatusCodes.Status404NotFound, "convite_invalido", "Convite inválido ou expirado. Peça um novo link ao organizador.");
        await db.SaveChangesAsync(ct);

        return Results.Ok(new ConviteAceitoResponse(bolao.Id, bolao.Nome));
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
            bolao.GarantirQuePodeSair(participacao,
                await db.Jogos.AnyAsync(j => j.ParticipacaoId == participacao.Id, ct),
                await db.Jogos.AnyAsync(j => j.ParticipacaoId == participacao.Id && j.ApostadoEm != null, ct), agora);
            db.Participacoes.Remove(participacao);
        }

        // O convite feito a quem sai voltaria a aparecer na tela inicial dela. O link pessoal de quem não tem conta
        // não traz ninguém de volta: só passa aquela participação para uma conta.
        var convites = await db.Convites
            .Where(c => c.GrupoId == bolao.GrupoId && c.RevogadoEm == null && c.ParticipacaoId == null
                && (c.ConvidadoId == usuarioId || (!saindo && c.ConvidadoId == null)))
            .ToListAsync(ct);
        foreach (var convite in convites)
            convite.Revogar(agora);
        await db.SaveChangesAsync(ct);

        return Results.NoContent();
    }

    /// <summary>
    /// Organizador cadastra alguém sem conta, só com o nome, para registrar os jogos e o pagamento dessa pessoa. Mesmo
    /// prazo de quem entra com conta.
    /// </summary>
    private static async Task<IResult> CadastrarSemConta(
        Guid id, PessoaSemContaRequest req, ClaimsPrincipal principal, BolaoDbContext db, Acesso acesso, TimeProvider relogio, CancellationToken ct)
    {
        var (acessoAoBolao, recusa) = await acesso.ParaOrganizarAsync(id, principal.UsuarioId(), ct);
        if (acessoAoBolao is null)
            return recusa!;
        if (string.IsNullOrWhiteSpace(req.Nome))
            return new Validacao().Erro("nome", "Informe o nome da pessoa.").Resultado();
        if (req.Nome.Length > Participacao.TamanhoMaximoDoNome)
            return new Validacao().Erro("nome", $"No máximo {Participacao.TamanhoMaximoDoNome} caracteres.").Resultado();

        var agora = relogio.GetUtcNow();
        if (agora >= acessoAoBolao.Bolao.PrazoParaPagamento)
            return Problemas.Regra("prazo_encerrado", "O prazo para entrar neste bolão já acabou.");

        var participacao = Participacao.SemContaComNome(id, req.Nome, agora);
        // Nomes iguais confundem a lista, o rateio e a planilha.
        var nomes = await db.Participacoes.Where(p => p.BolaoId == id)
            .Select(p => p.Nome ?? db.Users.Where(u => u.Id == p.UsuarioId).Select(u => u.Nome).FirstOrDefault() ?? "")
            .ToListAsync(ct);
        var normalizado = BuscaDeNome.Normalizar(participacao.Nome!);
        if (nomes.Any(n => BuscaDeNome.Normalizar(n) == normalizado))
            return Problemas.Regra("nome_repetido", "Já tem alguém com esse nome no bolão. Use um sobrenome ou apelido.");

        db.Participacoes.Add(participacao);
        await db.SaveChangesAsync(ct);
        return Results.Created($"/pools/{id}",
            new BoloesEndpoints.ParticipanteResponse(participacao.Id, null, participacao.Nome!, false, null));
    }

    /// <summary>Tira quem foi cadastrado sem conta, com os jogos, nas mesmas condições de quem sai do bolão.</summary>
    private static async Task<IResult> RemoverSemConta(
        Guid id, Guid participacaoId, ClaimsPrincipal principal, BolaoDbContext db, Acesso acesso, TimeProvider relogio, CancellationToken ct)
    {
        var (acessoAoBolao, recusa) = await acesso.ParaOrganizarAsync(id, principal.UsuarioId(), ct);
        if (acessoAoBolao is null)
            return recusa!;
        if (await db.Participacoes.SingleOrDefaultAsync(p => p.Id == participacaoId && p.BolaoId == id && p.UsuarioId == null, ct) is not { } participacao)
            return Problemas.NaoEncontrado("Esta pessoa não está mais no bolão.");

        acessoAoBolao.Bolao.GarantirQuePodeSair(participacao,
            await db.Jogos.AnyAsync(j => j.ParticipacaoId == participacao.Id, ct),
            await db.Jogos.AnyAsync(j => j.ParticipacaoId == participacao.Id && j.ApostadoEm != null, ct), relogio.GetUtcNow());
        db.Participacoes.Remove(participacao);
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    /// <summary>
    /// Link pessoal para quem foi cadastrado sem conta: ao entrar por ele (com conta nova ou já existente), a pessoa
    /// fica com os jogos e o pagamento. Um novo link substitui o anterior.
    /// </summary>
    private static async Task<IResult> LinkDoVinculo(
        Guid id, Guid participacaoId, ClaimsPrincipal principal, BolaoDbContext db, Acesso acesso,
        TimeProvider relogio, IOptions<OpcoesDoApp> app, CancellationToken ct)
    {
        var usuarioId = principal.UsuarioId();
        var (acessoAoBolao, recusa) = await acesso.ParaOrganizarAsync(id, usuarioId, ct);
        if (acessoAoBolao is null)
            return recusa!;
        if (!await db.Participacoes.AnyAsync(p => p.Id == participacaoId && p.BolaoId == id && p.UsuarioId == null, ct))
            return Problemas.NaoEncontrado("Esta pessoa já tem conta ou não está mais no bolão.");

        var agora = relogio.GetUtcNow();
        foreach (var anterior in await db.Convites.Where(c => c.ParticipacaoId == participacaoId && c.RevogadoEm == null).ToListAsync(ct))
            anterior.Revogar(agora);

        var codigo = CodigoDeConvite.Gerar();
        var convite = Convite.ParaVincular(
            acessoAoBolao.Bolao.GrupoId, codigo, usuarioId, participacaoId, agora, agora.AddDays(CodigoDeConvite.ValidadeDoVinculoEmDias));
        db.Convites.Add(convite);
        await db.SaveChangesAsync(ct);

        var link = CodigoDeConvite.Link(app.Value, codigo);
        return Results.Created(link, new ConviteResponse(codigo, link, convite.ExpiraEm!.Value));
    }
}
