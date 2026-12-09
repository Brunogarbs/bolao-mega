using System.Globalization;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Bolao.Api.Autenticacao;
using Bolao.Api.Comum;
using Bolao.Domain.Boloes;
using Bolao.Domain.Grupos;
using Bolao.Domain.Loterias;
using Bolao.Infra.Email;
using Bolao.Infra.Identidade;
using Bolao.Infra.Persistencia;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Bolao.Api.Boloes;

/// <summary>Convidar alguém pelo nome de usuário ou e-mail, e os convites que a pessoa recebeu.</summary>
public static partial class ConvitesPorEmailEndpoints
{
    public sealed record ConvidarRequest(string? Destinatario);
    public sealed record ConviteRecebidoResponse(
        string Codigo, Guid BolaoId, string Bolao, Loteria Loteria, int Concurso, decimal ValorPorPessoa,
        string ConvidadoPor, DateTimeOffset ExpiraEm);

    private const int ValidadeEmDias = 7;

    /// <summary>Os e-mails saem todos da mesma conta, que tem limite diário no provedor e reputação a zelar.</summary>
    public const int MaximoPorDia = 50;

    // O mesmo formato que o site aceita para enviar: um endereço só.
    [GeneratedRegex(@"^[^\s@,;<>""]+@[^\s@,;<>""]+\.[^\s@,;<>""]+$")]
    private static partial Regex FormatoDeEmail();

    public static void MapConvitesPorEmail(this IEndpointRouteBuilder app)
    {
        // Limite por IP: a resposta diz se um nome de usuário existe.
        app.MapPost("/pools/{id:guid}/invites/email", Convidar)
            .RequireRateLimiting(ConfiguracaoDeAutenticacao.PoliticaDeLimiteDaAutenticacao).WithTags("Pessoas");
        app.MapGet("/me/invites", Recebidos).WithTags("Pessoas");
        app.MapDelete("/me/invites/{bolaoId:guid}", Recusar).WithTags("Pessoas");
    }

    /// <summary>
    /// Pelo nome de usuário, diz se a pessoa não existe ou já está no bolão. Pelo e-mail, a resposta é sempre a
    /// mesma, para não revelar quem tem conta nem de quem é o endereço.
    /// </summary>
    private static async Task<IResult> Convidar(
        Guid id, ConvidarRequest req, ClaimsPrincipal principal, BolaoDbContext db, Acesso acesso, UserManager<Usuario> usuarios,
        IntervaloEntreEmails intervalo, IEnviadorDeEmail enviador, TimeProvider relogio, IOptions<OpcoesDoApp> app, CancellationToken ct)
    {
        var usuarioId = principal.UsuarioId();
        if (await acesso.BolaoAsync(id, usuarioId, ct) is not { } acessoAoBolao)
            return Acesso.BolaoNaoEncontrado();
        if (!acessoAoBolao.PodeOrganizar)
            return Acesso.SomenteOrganizador();

        var validacao = new Validacao().Texto("destinatario", req.Destinatario, 254);
        if (!validacao.Valida)
            return validacao.Resultado();

        // "@ana" é como o app mostra o nome de usuário.
        var destinatario = req.Destinatario!.Trim().TrimStart('@');
        var porEmail = destinatario.Contains('@');
        if (porEmail && !FormatoDeEmail().IsMatch(destinatario))
            return new Validacao().Erro("destinatario", "Confira o e-mail digitado.").Resultado();

        var convidado = porEmail ? await usuarios.FindByEmailAsync(destinatario) : await usuarios.FindByNameAsync(destinatario);
        // E-mail não confirmado pode ser de outra pessoa: para o convite, a conta ainda não existe.
        if (convidado is not { EmailConfirmed: true })
            convidado = null;
        if (!porEmail && convidado is null)
            return new Validacao().Erro("destinatario", "Não encontramos esse usuário. Confira o nome ou convide pelo e-mail.").Resultado();

        var bolao = acessoAoBolao.Bolao;
        if (convidado is not null && await db.MembrosDoGrupo.AnyAsync(m => m.GrupoId == bolao.GrupoId && m.UsuarioId == convidado.Id, ct))
            return porEmail ? Results.Accepted() : new Validacao().Erro("destinatario", "Essa pessoa já está no bolão.").Resultado();

        var agora = relogio.GetUtcNow();
        var desde = agora.AddDays(-1);
        if (await db.Convites.CountAsync(c => c.CriadoPorId == usuarioId && c.EnviadoPorEmail && c.CriadoEm > desde, ct) >= MaximoPorDia)
            return Problemas.Regra("limite_de_convites", $"Você já enviou {MaximoPorDia} convites nas últimas 24 horas. Use o link de convite para chamar mais gente.");

        var para = convidado?.Email ?? destinatario;
        if (!intervalo.Reservar(id, "convite:" + para.ToUpperInvariant()))
            return Problemas.Erro(StatusCodes.Status429TooManyRequests, "convite_recente", "Você acabou de convidar essa pessoa. Espere um minuto para mandar de novo.");

        var convite = Convite.PorEmail(bolao.GrupoId, CodigoDeConvite.Gerar(), usuarioId, convidado?.Id, agora, agora.AddDays(ValidadeEmDias));
        db.Convites.Add(convite);
        await db.SaveChangesAsync(ct);

        var quemConvida = await db.Users.Where(u => u.Id == usuarioId).Select(u => u.Nome).SingleAsync(ct);
        await enviador.EnviarAsync(Montar(para, convidado?.Nome, quemConvida, bolao, CodigoDeConvite.Link(app.Value, convite.Codigo)), ct);
        return Results.Accepted();
    }

    private static MensagemDeEmail Montar(string para, string? nome, string quemConvida, BolaoDoGrupo bolao, string link)
    {
        var quem = NomeEmEmail.Primeiro(quemConvida) ?? "Um amigo";
        var qual = NomeEmEmail.DeBolao(bolao.Nome) is { } nomeDoBolao ? $"o bolão “{nomeDoBolao}”" : "um bolão";
        var loteria = bolao.Loteria == Loteria.MegaDaVirada ? "Mega da Virada" : "Mega-Sena";
        var valor = bolao.ValorPorPessoa.ToString("0.00", CultureInfo.InvariantCulture).Replace('.', ',');
        return new ModeloDeEmail(
            para, nome,
            Assunto: "Você recebeu um convite para um bolão da Mega",
            Titulo: "Chegou um convite para você",
            Pedido: $"{quem} chamou você para {qual}, da {loteria} (concurso {bolao.Concurso}), com R$ {valor} por pessoa. Se ainda não tem conta, dá para criar na hora.",
            Botao: "Ver o convite",
            Link: link,
            Validade: $"O convite vale por {ValidadeEmDias} dias.",
            Ressalva: "Se você não conhece quem convidou, ignore este e-mail.").Montar();
    }

    /// <summary>Um por bolão (o mais novo), só dos que a pessoa ainda não entrou.</summary>
    private static async Task<IResult> Recebidos(ClaimsPrincipal principal, BolaoDbContext db, TimeProvider relogio, CancellationToken ct)
    {
        var usuarioId = principal.UsuarioId();
        var agora = relogio.GetUtcNow();
        var convites = await Pendentes(db, usuarioId)
            .Where(c => c.ExpiraEm > agora && !db.MembrosDoGrupo.Any(m => m.GrupoId == c.GrupoId && m.UsuarioId == usuarioId))
            .Join(db.Boloes, c => c.GrupoId, b => b.GrupoId, (c, b) => new { Convite = c, Bolao = b })
            .Join(db.Users, x => x.Convite.CriadoPorId, u => u.Id, (x, u) => new { x.Convite, x.Bolao, ConvidadoPor = u.Nome })
            .AsNoTracking()
            .ToListAsync(ct);

        return Results.Ok(convites
            .GroupBy(x => x.Bolao.Id)
            .Select(g => g.MaxBy(x => x.Convite.CriadoEm)!)
            .OrderByDescending(x => x.Convite.CriadoEm)
            .Select(x => new ConviteRecebidoResponse(
                x.Convite.Codigo, x.Bolao.Id, x.Bolao.Nome, x.Bolao.Loteria, x.Bolao.Concurso, x.Bolao.ValorPorPessoa,
                x.ConvidadoPor, x.Convite.ExpiraEm!.Value)));
    }

    /// <summary>Recusa todos os convites que a pessoa recebeu para o bolão. Quem convidou não é avisado.</summary>
    private static async Task<IResult> Recusar(
        Guid bolaoId, ClaimsPrincipal principal, BolaoDbContext db, TimeProvider relogio, CancellationToken ct)
    {
        var convites = await Pendentes(db, principal.UsuarioId())
            .Where(c => db.Boloes.Any(b => b.Id == bolaoId && b.GrupoId == c.GrupoId))
            .ToListAsync(ct);
        foreach (var convite in convites)
            convite.Revogar(relogio.GetUtcNow());
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static IQueryable<Convite> Pendentes(BolaoDbContext db, Guid usuarioId) =>
        db.Convites.Where(c => c.ConvidadoId == usuarioId && c.RevogadoEm == null);
}
