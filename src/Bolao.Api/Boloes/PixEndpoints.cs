using System.Security.Claims;
using Bolao.Api.Autenticacao;
using Bolao.Api.Comum;
using Bolao.Domain.Boloes;
using Bolao.Domain.Pagamentos;
using Bolao.Infra.Persistencia;

namespace Bolao.Api.Boloes;

/// <summary>A chave Pix de quem recebe e o código "copia e cola" com o valor por pessoa.</summary>
public static class PixEndpoints
{
    public sealed record DefinirPixRequest(TipoDeChavePix? Tipo, string? Chave, string? Recebedor);
    public sealed record PixResponse(TipoDeChavePix Tipo, string Chave, string Recebedor, decimal Valor, string CopiaECola);

    public static void MapPix(this IEndpointRouteBuilder app)
    {
        var pix = app.MapGroup("/pools/{id:guid}/pix").WithTags("Pix");
        pix.MapGet("", Obter);
        pix.MapPut("", Definir).UmaGravacaoPorVez();
        pix.MapDelete("", Remover).UmaGravacaoPorVez();
    }

    private static async Task<IResult> Obter(Guid id, ClaimsPrincipal principal, Acesso acesso, CancellationToken ct)
    {
        if (await acesso.BolaoAsync(id, principal.UsuarioId(), ct) is not { } acessoAoBolao)
            return Acesso.BolaoNaoEncontrado();
        return acessoAoBolao.Bolao is { TipoDaChavePix: { } tipo, RecebedorDoPix: { } recebedor } bolao && ChavePix.Ler(tipo, bolao.ChavePix) is { } chave
            ? Results.Ok(new PixResponse(tipo, chave.Valor, recebedor, bolao.ValorPorPessoa, PixCopiaECola.Gerar(chave, recebedor, bolao.ValorPorPessoa)))
            : Problemas.Erro(StatusCodes.Status404NotFound, "pix_nao_informado", "Quem criou o bolão ainda não informou a chave Pix.");
    }

    private static async Task<IResult> Definir(
        Guid id, DefinirPixRequest req, ClaimsPrincipal principal, BolaoDbContext db, Acesso acesso, CancellationToken ct)
    {
        var (bolao, erro) = await ParaAlterarAsync(id, principal.UsuarioId(), acesso, ct);
        if (erro is not null)
            return erro;

        var validacao = new Validacao()
            .Obrigatorio("tipo", req.Tipo)
            .Texto("chave", req.Chave, ChavePix.TamanhoMaximo)
            .Texto("recebedor", req.Recebedor, BolaoDoGrupo.TamanhoMaximoDoNome);
        if (!validacao.Valida)
            return validacao.Resultado();
        if (ChavePix.Ler(req.Tipo!.Value, req.Chave) is not { } chave)
            return validacao.Erro("chave", "Esta chave não é válida para o tipo escolhido. Confira os números.").Resultado();

        bolao!.DefinirPix(chave, req.Recebedor!);
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static async Task<IResult> Remover(Guid id, ClaimsPrincipal principal, BolaoDbContext db, Acesso acesso, CancellationToken ct)
    {
        var (bolao, erro) = await ParaAlterarAsync(id, principal.UsuarioId(), acesso, ct);
        if (erro is not null)
            return erro;
        bolao!.RemoverPix();
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static async Task<(BolaoDoGrupo? Bolao, IResult? Erro)> ParaAlterarAsync(Guid id, Guid usuarioId, Acesso acesso, CancellationToken ct)
    {
        if (await acesso.BolaoAsync(id, usuarioId, ct, rastrear: true) is not { } acessoAoBolao)
            return (null, Acesso.BolaoNaoEncontrado());
        return acessoAoBolao.Bolao.PodeDefinirPix(usuarioId)
            ? (acessoAoBolao.Bolao, null)
            : (null, Problemas.SemPermissao("Só quem criou o bolão pode mudar a chave Pix."));
    }
}
