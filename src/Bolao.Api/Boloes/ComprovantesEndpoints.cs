using System.Security.Claims;
using Bolao.Api.Autenticacao;
using Bolao.Api.Comum;
using Bolao.Domain.Comprovantes;
using Bolao.Infra.Persistencia;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Net.Http.Headers;

namespace Bolao.Api.Boloes;

/// <summary>Foto ou PDF dos bilhetes apostados: organizador anexa, todos do bolão veem.</summary>
public static class ComprovantesEndpoints
{
    public sealed record ComprovanteResponse(
        Guid Id, string NomeDoArquivo, string TipoDeConteudo, long TamanhoEmBytes, string EnviadoPor, DateTimeOffset EnviadoEm, bool PossoExcluir);

    public static void MapComprovantes(this IEndpointRouteBuilder app)
    {
        var bilhetes = app.MapGroup("/pools/{id:guid}/tickets").WithTags("Comprovantes");
        bilhetes.MapGet("", Listar);
        // A sessão vai no cabeçalho Authorization, não em cookie: não há o que falsificar por CSRF aqui.
        bilhetes.MapPost("", Anexar).DisableAntiforgery().ComEnvioDeAte(LimitesDeUso.MaiorEnvioDeBilhete).UmaGravacaoPorVez();
        bilhetes.MapGet("/{comprovanteId:guid}", Abrir);
        bilhetes.MapDelete("/{comprovanteId:guid}", Excluir).UmaGravacaoPorVez();
    }

    private static async Task<IResult> Listar(Guid id, ClaimsPrincipal principal, BolaoDbContext db, Acesso acesso, CancellationToken ct)
    {
        var usuarioId = principal.UsuarioId();
        if (await acesso.BolaoAsync(id, usuarioId, ct) is not { } acessoAoBolao)
            return Acesso.BolaoNaoEncontrado();

        var comprovantes = await db.Comprovantes.AsNoTracking()
            .Where(c => c.BolaoId == id)
            .Join(db.Users, c => c.EnviadoPorId, u => u.Id, (c, u) => new { Comprovante = c, u.Nome })
            .OrderBy(x => x.Comprovante.EnviadoEm).ThenBy(x => x.Comprovante.Id)
            .ToListAsync(ct);
        return Results.Ok(comprovantes.Select(x => new ComprovanteResponse(
            x.Comprovante.Id, x.Comprovante.NomeDoArquivo, x.Comprovante.TipoDeConteudo, x.Comprovante.TamanhoEmBytes, x.Nome, x.Comprovante.EnviadoEm,
            acessoAoBolao.PodeOrganizar && x.Comprovante.PodeSerExcluidoPor(usuarioId, acessoAoBolao.Bolao.CriadoPorId))));
    }

    private static async Task<IResult> Anexar(
        Guid id, IFormFile? arquivo, [FromForm] Guid? chaveDeEnvio, ClaimsPrincipal principal, BolaoDbContext db, Acesso acesso, TimeProvider relogio, CancellationToken ct)
    {
        var usuarioId = principal.UsuarioId();
        if (await acesso.BolaoAsync(id, usuarioId, ct) is not { } acessoAoBolao)
            return Acesso.BolaoNaoEncontrado();
        if (!acessoAoBolao.PodeOrganizar)
            return Acesso.SomenteOrganizador();
        if (arquivo is null || arquivo.Length == 0)
            return new Validacao().Erro("arquivo", "Escolha uma foto ou um PDF.").Resultado();
        if (arquivo.Length > Comprovante.TamanhoMaximoEmBytes)
            return new Validacao().Erro("arquivo", "O arquivo deve ter até 4 MB.").Resultado();

        // O limite por pessoa soma todos os bolões dela.
        await db.TravarPessoaAsync(usuarioId, ct);
        if (chaveDeEnvio is not null && await db.Comprovantes
                .Where(c => c.EnviadoPorId == usuarioId && c.BolaoId == id && c.ChaveDeEnvio == chaveDeEnvio)
                .Select(c => (Guid?)c.Id).SingleOrDefaultAsync(ct) is { } jaAnexado)
            return Results.Ok(new { Id = jaAnexado });

        var conteudo = new byte[arquivo.Length];
        await using (var origem = arquivo.OpenReadStream())
            await origem.ReadExactlyAsync(conteudo, ct);

        var nome = Path.GetFileName(arquivo.FileName.Replace('\\', '/'));
        if (nome.Length > Comprovante.TamanhoMaximoDoNome)
            nome = nome[^Comprovante.TamanhoMaximoDoNome..];
        var comprovante = new Comprovante(
            id, string.IsNullOrWhiteSpace(nome) ? "bilhete" : nome, TipoDoArquivo.Detectar(conteudo), conteudo.Length, usuarioId, relogio.GetUtcNow(), chaveDeEnvio);
        Comprovante.GarantirEspaco(
            await db.Comprovantes.CountAsync(c => c.BolaoId == id, ct),
            await db.Comprovantes.Where(c => c.BolaoId == id).SumAsync(c => c.TamanhoEmBytes, ct),
            await db.Comprovantes.Where(c => c.EnviadoPorId == usuarioId).SumAsync(c => c.TamanhoEmBytes, ct),
            conteudo.Length);

        db.Comprovantes.Add(comprovante);
        db.ArquivosDosComprovantes.Add(new ArquivoDoComprovante { ComprovanteId = comprovante.Id, Conteudo = conteudo });
        await db.SaveChangesAsync(ct);
        return Results.Created($"/pools/{id}/tickets/{comprovante.Id}", new { comprovante.Id });
    }

    private static async Task<IResult> Abrir(
        Guid id, Guid comprovanteId, HttpContext contexto, ClaimsPrincipal principal, BolaoDbContext db, Acesso acesso, CancellationToken ct)
    {
        if (await acesso.BolaoAsync(id, principal.UsuarioId(), ct) is null)
            return Acesso.BolaoNaoEncontrado();
        var arquivo = await db.Comprovantes
            .Where(c => c.Id == comprovanteId && c.BolaoId == id)
            .Join(db.ArquivosDosComprovantes, c => c.Id, a => a.ComprovanteId, (c, a) => new { c.NomeDoArquivo, c.TipoDeConteudo, a.Conteudo })
            .SingleOrDefaultAsync(ct);
        if (arquivo is null)
            return NaoEncontrado();

        // Abre no navegador em vez de baixar; o nome só vale se a pessoa salvar.
        var disposicao = new ContentDispositionHeaderValue("inline");
        disposicao.SetHttpFileName(arquivo.NomeDoArquivo);
        contexto.Response.Headers.ContentDisposition = disposicao.ToString();
        contexto.Response.Headers.XContentTypeOptions = "nosniff";
        return Results.Bytes(arquivo.Conteudo, arquivo.TipoDeConteudo);
    }

    private static async Task<IResult> Excluir(
        Guid id, Guid comprovanteId, ClaimsPrincipal principal, BolaoDbContext db, Acesso acesso, CancellationToken ct)
    {
        var usuarioId = principal.UsuarioId();
        if (await acesso.BolaoAsync(id, usuarioId, ct) is not { } acessoAoBolao)
            return Acesso.BolaoNaoEncontrado();
        if (!acessoAoBolao.PodeOrganizar)
            return Acesso.SomenteOrganizador();
        if (await db.Comprovantes.SingleOrDefaultAsync(c => c.Id == comprovanteId && c.BolaoId == id, ct) is not { } comprovante)
            return NaoEncontrado();
        if (!comprovante.PodeSerExcluidoPor(usuarioId, acessoAoBolao.Bolao.CriadoPorId))
            return Problemas.SemPermissao("Só quem anexou o bilhete ou quem criou o bolão pode excluí-lo.");

        db.Comprovantes.Remove(comprovante);
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static IResult NaoEncontrado() => Problemas.NaoEncontrado("Bilhete não encontrado.");
}
