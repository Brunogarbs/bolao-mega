using System.Security.Claims;
using System.Text.RegularExpressions;
using Bolao.Api.Autenticacao;
using Bolao.Api.Comum;
using Bolao.Domain.Boloes;
using Bolao.Domain.Grupos;
using Bolao.Domain.Importacao;
using Bolao.Domain.Loterias;
using Bolao.Infra.Email;
using Bolao.Infra.Persistencia;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Bolao.Api.Boloes;

/// <summary>Achar um bolão pelo código ou nome e pedir para entrar; o organizador aprova ou recusa.</summary>
public static partial class BuscaEndpoints
{
    public sealed record PedirEntradaRequest(string? Codigo);

    public enum MinhaSituacao { Nenhuma, NoBolao, Pendente, Recusado }

    /// <param name="BolaoId">Só para quem já está no bolão.</param>
    /// <param name="PodePedirEm">Depois de uma recusa, quando dá para pedir de novo.</param>
    public sealed record BolaoEncontradoResponse(
        string Codigo, string Nome, Loteria Loteria, int Concurso, int DezenasPorJogo, decimal ValorPorPessoa,
        DateTimeOffset PrazoParaPagamento, bool SoAcompanha, int Pessoas, string Organizador,
        MinhaSituacao Situacao, Guid? BolaoId, DateTimeOffset? PodePedirEm);
    public sealed record PedidoParaAprovarResponse(Guid Id, Guid BolaoId, string Bolao, string Nome, string Usuario, DateTimeOffset PedidoEm);
    public sealed record MeuPedidoResponse(Guid Id, string Bolao, Loteria Loteria, int Concurso, DateTimeOffset PedidoEm);

    private const int MinimoDeLetras = 3;
    private const int MaximoDeResultados = 20;

    /// <summary>Cada pedido manda um e-mail para quem criou o bolão.</summary>
    public const int MaximoDePedidosPorDia = 20;

    [GeneratedRegex("^[0-9A-F]{8}$")]
    private static partial Regex FormatoDoCodigo();

    public static void MapBusca(this IEndpointRouteBuilder app)
    {
        var busca = app.MapGroup("").WithTags("Busca");
        // Limite por IP: sem ele daria para varrer nomes e códigos.
        busca.MapGet("/pools/search", Buscar).RequireRateLimiting(LimitesDeUso.PoliticaDaAutenticacao);
        busca.MapPost("/join-requests", Pedir).RequireRateLimiting(LimitesDeUso.PoliticaDaAutenticacao);
        busca.MapGet("/join-requests", ParaAprovar);
        busca.MapPost("/join-requests/{id:guid}/approve", Aprovar).UmaGravacaoPorVezNoBolaoDoPedido();
        busca.MapPost("/join-requests/{id:guid}/reject", Recusar).UmaGravacaoPorVezNoBolaoDoPedido();
        busca.MapGet("/me/join-requests", Meus);
        busca.MapDelete("/me/join-requests/{id:guid}", Cancelar).UmaGravacaoPorVezNoBolaoDoPedido();
    }

    /// <summary>
    /// O código acha qualquer bolão, porque só o conhece quem o recebeu. O nome acha só os que o organizador deixou
    /// aparecer e em que ainda dá para participar.
    /// </summary>
    private static async Task<IResult> Buscar(string? q, ClaimsPrincipal principal, BolaoDbContext db, TimeProvider relogio, CancellationToken ct)
    {
        var validacao = new Validacao().Texto("q", q, BolaoDoGrupo.TamanhoMaximoDoNome);
        if (!validacao.Valida)
            return validacao.Resultado();
        var nome = BuscaDeNome.Normalizar(q!);
        if (nome.Length < MinimoDeLetras)
            return new Validacao().Erro("q", $"Digite pelo menos {MinimoDeLetras} letras do nome, ou o código.").Resultado();

        var usuarioId = principal.UsuarioId();
        var agora = relogio.GetUtcNow();
        var codigo = LerCodigo(q);
        var encontrados = await db.Boloes.AsNoTracking()
            .Where(b => b.Codigo == codigo || (b.ApareceNaBusca && b.PrazoParaPagamento > agora && b.NomeDeBusca.Contains(nome)))
            .OrderByDescending(b => b.Codigo == codigo).ThenBy(b => b.PrazoParaPagamento).ThenBy(b => b.Id)
            .Take(MaximoDeResultados)
            .Join(db.Users, b => b.CriadoPorId, u => u.Id, (b, u) => new
            {
                Bolao = b,
                Organizador = u.Nome,
                Pessoas = db.MembrosDoGrupo.Count(m => m.GrupoId == b.GrupoId),
                SouMembro = db.MembrosDoGrupo.Any(m => m.GrupoId == b.GrupoId && m.UsuarioId == usuarioId),
            })
            .ToListAsync(ct);

        var grupos = encontrados.Select(x => x.Bolao.GrupoId).ToArray();
        var pedidos = await db.PedidosDeEntrada.AsNoTracking()
            .Where(p => p.UsuarioId == usuarioId && grupos.Contains(p.GrupoId)).ToListAsync(ct);

        return Results.Ok(encontrados
            .OrderByDescending(x => x.Bolao.Codigo == codigo).ThenBy(x => x.Bolao.PrazoParaPagamento)
            .Select(x =>
            {
                var meus = pedidos.Where(p => p.GrupoId == x.Bolao.GrupoId).ToList();
                var impedidoAte = meus.Max(p => p.ImpedeNovoPedidoAte(agora));
                var situacao = x.SouMembro ? MinhaSituacao.NoBolao
                    : meus.Any(p => p.Situacao == SituacaoDoPedido.Pendente) ? MinhaSituacao.Pendente
                    : impedidoAte is not null ? MinhaSituacao.Recusado
                    : MinhaSituacao.Nenhuma;
                return new BolaoEncontradoResponse(
                    x.Bolao.Codigo, x.Bolao.Nome, x.Bolao.Loteria, x.Bolao.Concurso, x.Bolao.DezenasPorJogo, x.Bolao.ValorPorPessoa,
                    x.Bolao.PrazoParaPagamento, agora >= x.Bolao.PrazoParaPagamento, x.Pessoas, x.Organizador,
                    situacao, x.SouMembro ? x.Bolao.Id : null, situacao == MinhaSituacao.Recusado ? impedidoAte : null);
            }));
    }

    /// <summary>Pede para entrar e avisa quem criou o bolão. Repetir um pedido pendente não faz nada.</summary>
    private static async Task<IResult> Pedir(
        PedirEntradaRequest req, ClaimsPrincipal principal, BolaoDbContext db, IntervaloEntreEmails intervalo, IEnviadorDeEmail enviador,
        TimeProvider relogio, IOptions<OpcoesDoApp> app, CancellationToken ct)
    {
        var codigo = LerCodigo(req.Codigo);
        var bolao = codigo is null ? null : await db.Boloes.AsNoTracking().SingleOrDefaultAsync(b => b.Codigo == codigo, ct);
        if (bolao is null)
            return Acesso.BolaoNaoEncontrado();

        var usuarioId = principal.UsuarioId();
        var agora = relogio.GetUtcNow();
        if (await db.MembrosDoGrupo.AnyAsync(m => m.GrupoId == bolao.GrupoId && m.UsuarioId == usuarioId, ct))
            return Problemas.Regra("ja_esta_no_bolao", "Você já está neste bolão.");

        var anteriores = await db.PedidosDeEntrada.AsNoTracking().Where(p => p.UsuarioId == usuarioId && p.GrupoId == bolao.GrupoId).ToListAsync(ct);
        if (anteriores.Any(p => p.Situacao == SituacaoDoPedido.Pendente))
            return Results.Accepted();
        if (anteriores.Any(p => p.ImpedeNovoPedidoAte(agora) is not null))
            return Problemas.Regra("pedido_recusado", $"Seu pedido não foi aceito. Dá para pedir de novo {PedidoDeEntrada.EsperaAposRecusa.Days} dias depois da resposta.");
        var desde = agora.AddDays(-1);
        if (await db.PedidosDeEntrada.CountAsync(p => p.UsuarioId == usuarioId && p.PedidoEm > desde, ct) >= MaximoDePedidosPorDia)
            return Problemas.Regra("limite_de_pedidos", $"Você já fez {MaximoDePedidosPorDia} pedidos nas últimas 24 horas. Tente de novo amanhã.");

        db.PedidosDeEntrada.Add(new PedidoDeEntrada(bolao.GrupoId, usuarioId, agora));
        await db.SaveChangesAsync(ct);

        // Quem cancela e pede de novo em seguida não enche a caixa de quem criou: o pedido aparece no app do mesmo jeito.
        if (intervalo.Reservar(bolao.GrupoId, "pedido:" + usuarioId))
        {
            var criador = await db.Users.AsNoTracking().SingleAsync(u => u.Id == bolao.CriadoPorId, ct);
            var quemPede = await db.Users.Where(u => u.Id == usuarioId).Select(u => u.Nome).SingleAsync(ct);
            await enviador.EnviarAsync(new ModeloDeEmail(
                criador.Email!, criador.Nome,
                Assunto: "Alguém quer entrar no seu bolão",
                Titulo: "Novo pedido para entrar",
                Pedido: $"{NomeEmEmail.Primeiro(quemPede) ?? "Uma pessoa"} achou {NomeDoBolao(bolao, "seu bolão")} na busca e pediu para entrar. Veja quem é e responda no site.",
                Botao: "Ver o pedido",
                Link: LinkDoBolao(app.Value, bolao),
                Validade: "A pessoa só entra se você aprovar.",
                Ressalva: "Se você não conhece quem pediu, é só recusar.").Montar(), ct);
        }
        return Results.Accepted();
    }

    /// <summary>Pedidos pendentes de todos os bolões que a pessoa organiza.</summary>
    private static async Task<IResult> ParaAprovar(ClaimsPrincipal principal, BolaoDbContext db, CancellationToken ct)
    {
        var usuarioId = principal.UsuarioId();
        var pedidos = await db.PedidosDeEntrada
            .Where(p => p.Situacao == SituacaoDoPedido.Pendente
                && db.MembrosDoGrupo.Any(m => m.GrupoId == p.GrupoId && m.UsuarioId == usuarioId && (m.Papel == Papel.Dono || m.Papel == Papel.Admin)))
            .Join(db.Boloes, p => p.GrupoId, b => b.GrupoId, (p, b) => new { Pedido = p, Bolao = b })
            .Join(db.Users, x => x.Pedido.UsuarioId, u => u.Id, (x, u) => new { x.Pedido.Id, BolaoId = x.Bolao.Id, Bolao = x.Bolao.Nome, u.Nome, u.UserName, x.Pedido.PedidoEm })
            .OrderBy(x => x.PedidoEm)
            .ToListAsync(ct);
        return Results.Ok(pedidos.Select(p => new PedidoParaAprovarResponse(p.Id, p.BolaoId, p.Bolao, p.Nome, p.UserName!, p.PedidoEm)));
    }

    private static async Task<IResult> Aprovar(
        Guid id, ClaimsPrincipal principal, BolaoDbContext db, Acesso acesso, IEnviadorDeEmail enviador,
        TimeProvider relogio, IOptions<OpcoesDoApp> app, CancellationToken ct)
    {
        var (pedido, bolao, erro) = await ParaResponderAsync(id, principal.UsuarioId(), db, acesso, ct);
        if (erro is not null)
            return erro;

        var agora = relogio.GetUtcNow();
        pedido!.Aprovar(principal.UsuarioId(), agora);
        var participando = await EntradaNoBolao.EntrarAsync(db, bolao!, pedido.UsuarioId, agora, ct);
        await db.SaveChangesAsync(ct);

        var pessoa = await db.Users.AsNoTracking().SingleAsync(u => u.Id == pedido.UsuarioId, ct);
        await enviador.EnviarAsync(new ModeloDeEmail(
            pessoa.Email!, pessoa.Nome,
            Assunto: "Seu pedido para entrar no bolão foi aceito",
            Titulo: "Você está no bolão",
            Pedido: $"Seu pedido para entrar em {NomeDoBolao(bolao!, "um bolão")} foi aceito.",
            Botao: "Abrir o bolão",
            Link: LinkDoBolao(app.Value, bolao!),
            Validade: participando ? "Veja lá o valor e os prazos para pagar e jogar." : "O prazo para participar já acabou, mas você pode acompanhar.",
            Ressalva: "Se você não pediu para entrar, ignore este e-mail.").Montar(), ct);
        return Results.NoContent();
    }

    /// <summary>Quem pediu não recebe e-mail; vê na busca que não foi aceito.</summary>
    private static async Task<IResult> Recusar(
        Guid id, ClaimsPrincipal principal, BolaoDbContext db, Acesso acesso, TimeProvider relogio, CancellationToken ct)
    {
        var (pedido, _, erro) = await ParaResponderAsync(id, principal.UsuarioId(), db, acesso, ct);
        if (erro is not null)
            return erro;

        pedido!.Recusar(principal.UsuarioId(), relogio.GetUtcNow());
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static async Task<IResult> Meus(ClaimsPrincipal principal, BolaoDbContext db, CancellationToken ct)
    {
        var usuarioId = principal.UsuarioId();
        var pedidos = await db.PedidosDeEntrada
            .Where(p => p.UsuarioId == usuarioId && p.Situacao == SituacaoDoPedido.Pendente)
            .Join(db.Boloes, p => p.GrupoId, b => b.GrupoId, (p, b) => new { p.Id, b.Nome, b.Loteria, b.Concurso, p.PedidoEm })
            .OrderByDescending(p => p.PedidoEm)
            .ToListAsync(ct);
        return Results.Ok(pedidos.Select(p => new MeuPedidoResponse(p.Id, p.Nome, p.Loteria, p.Concurso, p.PedidoEm)));
    }

    private static async Task<IResult> Cancelar(Guid id, ClaimsPrincipal principal, BolaoDbContext db, TimeProvider relogio, CancellationToken ct)
    {
        var usuarioId = principal.UsuarioId();
        if (await db.PedidosDeEntrada.SingleOrDefaultAsync(p => p.Id == id && p.UsuarioId == usuarioId, ct) is not { } pedido)
            return PedidoNaoEncontrado();

        pedido.Cancelar(relogio.GetUtcNow());
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static async Task<(PedidoDeEntrada? Pedido, BolaoDoGrupo? Bolao, IResult? Erro)> ParaResponderAsync(
        Guid id, Guid usuarioId, BolaoDbContext db, Acesso acesso, CancellationToken ct)
    {
        var pedido = await db.PedidosDeEntrada.SingleOrDefaultAsync(p => p.Id == id, ct);
        var papel = pedido is null ? null : await acesso.PapelNoGrupoAsync(pedido.GrupoId, usuarioId, ct);
        if (papel is null)
            return (null, null, PedidoNaoEncontrado());
        if (papel is not (Papel.Dono or Papel.Admin))
            return (null, null, Acesso.SomenteOrganizador());
        return (pedido, await db.Boloes.AsNoTracking().SingleAsync(b => b.GrupoId == pedido!.GrupoId, ct), null);
    }

    private static IResult PedidoNaoEncontrado() => Problemas.NaoEncontrado("Pedido não encontrado.");

    /// <summary>Aceita minúsculas, espaço e o hífen com que o site mostra o código. Nulo se não parece código.</summary>
    private static string? LerCodigo(string? texto)
    {
        var codigo = string.Concat((texto ?? "").Where(c => c != '-' && !char.IsWhiteSpace(c))).ToUpperInvariant();
        return FormatoDoCodigo().IsMatch(codigo) ? codigo : null;
    }

    private static string NomeDoBolao(BolaoDoGrupo bolao, string semNome) =>
        NomeEmEmail.DeBolao(bolao.Nome) is { } nome ? $"o bolão “{nome}”" : semNome;

    private static string LinkDoBolao(OpcoesDoApp app, BolaoDoGrupo bolao) => $"{app.UrlDoFront.TrimEnd('/')}/boloes/{bolao.Id}";
}
