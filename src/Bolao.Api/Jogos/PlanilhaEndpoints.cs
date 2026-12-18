using System.Globalization;
using System.Security.Claims;
using Bolao.Api.Autenticacao;
using Bolao.Api.Comum;
using Bolao.Api.Resultados;
using Bolao.Domain.Boloes;
using Bolao.Domain.Importacao;
using Bolao.Domain.Jogos;
using Bolao.Infra.Persistencia;
using Bolao.Infra.Planilhas;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Bolao.Api.Jogos;

/// <summary>
/// Importar jogos de um .xlsx ou .csv em dois passos: a prévia lê o arquivo e não grava nada;
/// o lote grava o que a pessoa conferiu.
/// </summary>
public static class PlanilhaEndpoints
{
    public sealed record ColunaResponse(int Indice, string Letra, string? Titulo, string? Exemplo);
    /// <param name="Erros">Nomes do enum ErroDeJogo, mais "JogoRepetidoNaPlanilha". Vazio = pode gravar.</param>
    public sealed record JogoLidoResponse(int Linha, string? Pessoa, IReadOnlyList<int> Dezenas, string Texto, IReadOnlyList<string> Erros);
    /// <param name="Nome">Como está na planilha; nulo para as linhas sem nome.</param>
    /// <param name="ParticipacaoId">De quem parece ser; nulo quando não deu para saber ou quem importa não pode gravar por essa pessoa.</param>
    public sealed record PessoaDaPlanilhaResponse(string? Nome, int Jogos, Guid? ParticipacaoId);
    public sealed record PreviaResponse(
        IReadOnlyList<string> Abas, int Aba, IReadOnlyList<ColunaResponse> Colunas,
        IReadOnlyList<int> ColunasDasDezenas, int? ColunaDaPessoa,
        IReadOnlyList<JogoLidoResponse> Jogos, IReadOnlyList<PessoaDaPlanilhaResponse> Pessoas);

    public sealed record JogoDoLoteRequest(int Linha, Guid ParticipacaoId, int[]? Dezenas);
    public sealed record LoteRequest(JogoDoLoteRequest[]? Jogos);
    public sealed record JogoDoLoteResponse(int Linha, Guid? JogoId, IReadOnlyList<string> Erros);

    public const string JogoRepetidoNaPlanilha = nameof(JogoRepetidoNaPlanilha);
    /// <summary>Valor de colunaDaPessoa que significa "a planilha não tem nome" (ausente = detectar).</summary>
    private const int SemColunaDaPessoa = -1;
    private const int TamanhoMaximo = 2 * 1024 * 1024;

    private sealed record Participante(Guid ParticipacaoId, Guid? UsuarioId, string Nome, string? Usuario);

    public static void MapPlanilhaDeJogos(this IEndpointRouteBuilder app)
    {
        var jogos = app.MapGroup("/pools/{id:guid}/games").WithTags("Jogos");
        // A sessão vai no cabeçalho Authorization, não em cookie: não há o que falsificar por CSRF aqui.
        jogos.MapPost("/spreadsheet", LerPlanilha).DisableAntiforgery()
            .RequireRateLimiting(LimitesDeUso.PoliticaDaPlanilha).ComEnvioDeAte(LimitesDeUso.MaiorEnvioDePlanilha);
        jogos.MapPost("/batch", GravarLote).UmaGravacaoPorVez();
    }

    private static async Task<IResult> LerPlanilha(
        Guid id, IFormFile? arquivo, [FromForm] int? aba, [FromForm] string? colunasDasDezenas, [FromForm] int? colunaDaPessoa,
        ClaimsPrincipal principal, BolaoDbContext db, Acesso acesso, TimeProvider relogio, CancellationToken ct)
    {
        var usuarioId = principal.UsuarioId();
        if (await acesso.BolaoAsync(id, usuarioId, ct) is not { } acessoAoBolao)
            return Acesso.BolaoNaoEncontrado();
        var bolao = acessoAoBolao.Bolao;

        if (arquivo is null || arquivo.Length == 0)
            return ArquivoInvalido("Escolha um arquivo .xlsx ou .csv com conteúdo.");
        if (arquivo.Length > TamanhoMaximo)
            return ArquivoInvalido("O arquivo deve ter no máximo 2 MB.");
        var agora = relogio.GetUtcNow();
        if (await ResultadoDoBolao.TravaDosJogosAsync(db, bolao, agora, ct) is { } travado)
            return travado;

        var participantes = await ParticipantesAsync(db, id, ct);
        var permitidos = QuemPodeReceber(participantes, acessoAoBolao, usuarioId);
        if (permitidos.Length == 0)
            return SemParticipante();

        using var memoria = new MemoryStream();
        await arquivo.CopyToAsync(memoria, ct);

        IReadOnlyList<Tabela> abas;
        try
        {
            abas = LeitorDePlanilha.Ler(memoria.ToArray(), bolao.DezenasPorJogo);
        }
        catch (PlanilhaInvalidaException ex)
        {
            return ArquivoInvalido(ex.Message);
        }

        var nomes = participantes.SelectMany(NomesDe).ToArray();
        var deteccoes = abas.Select(t => DeteccaoDeColunas.Detectar(t, bolao.DezenasPorJogo, nomes)).ToArray();
        // Sem escolha, abre a aba que tem mais jogos.
        var escolhida = aba ?? Enumerable.Range(0, abas.Count).MaxBy(i => (deteccoes[i].JogosCertos, deteccoes[i].JogosLegiveis));
        if (escolhida < 0 || escolhida >= abas.Count)
            return new Validacao().Erro("aba", "Essa aba não existe no arquivo.").Resultado();

        var tabela = abas[escolhida];
        if (tabela.Excedeu)
            return ArquivoInvalido($"A planilha tem mais de {LeitorDePlanilha.MaximoDeLinhas} linhas. Divida em arquivos menores.");

        var colunas = deteccoes[escolhida].Colunas;
        if (!string.IsNullOrWhiteSpace(colunasDasDezenas))
        {
            if (LerIndices(colunasDasDezenas, tabela.QuantidadeDeColunas) is not { } indices)
                return new Validacao().Erro("colunasDasDezenas", "Escolha colunas que existem na planilha.").Resultado();
            colunas = colunas with { Dezenas = indices };
        }
        if (colunaDaPessoa is { } coluna)
        {
            if (coluna < SemColunaDaPessoa || coluna >= tabela.QuantidadeDeColunas)
                return new Validacao().Erro("colunaDaPessoa", "Escolha uma coluna que existe na planilha.").Resultado();
            colunas = colunas with { Pessoa = coluna == SemColunaDaPessoa ? null : coluna };
        }

        var lidos = LeituraDeJogos.Ler(tabela, colunas);
        var chaves = await JogosEndpoints.ChavesDoBolaoAsync(db, id, excetoJogoId: null, ct);
        var daPlanilha = new HashSet<string>();
        var jogos = lidos.Select(j =>
        {
            var validacao = ValidadorDeJogo.Validar(j.Dezenas.ToArray(), bolao.DezenasPorJogo, bolao.PrazoParaJogos, agora, chaves);
            var erros = validacao.Erros.Select(e => e.ToString()).ToList();
            if (validacao.Valido && !daPlanilha.Add(validacao.Chave!))
                erros.Add(JogoRepetidoNaPlanilha);
            return new JogoLidoResponse(j.Linha, j.Pessoa, j.Dezenas, j.Texto, erros);
        }).ToArray();

        var indice = BuscaDeNome.Indexar(participantes, NomesDe);
        var pessoas = lidos.GroupBy(j => j.Pessoa).Select(g =>
        {
            // Busca entre todos e só depois vê se pode: "Ana" não pode virar a Ana errada por falta de opção.
            var dono = g.Key is null ? null : indice.Encontrar(g.Key);
            return new PessoaDaPlanilhaResponse(g.Key, g.Count(), dono is not null && permitidos.Contains(dono) ? dono.ParticipacaoId : null);
        }).ToArray();

        return Results.Ok(new PreviaResponse(
            abas.Select(a => a.Nome).ToArray(), escolhida, DescreverColunas(tabela, colunas.Dezenas),
            colunas.Dezenas, colunas.Pessoa, jogos, pessoas));
    }

    /// <summary>
    /// Grava os jogos conferidos na prévia. Cada um só grava os próprios jogos; o organizador grava os de qualquer participante.
    /// Jogo inválido ou repetido volta com o erro e não impede os outros.
    /// </summary>
    private static async Task<IResult> GravarLote(
        Guid id, LoteRequest req, ClaimsPrincipal principal, BolaoDbContext db, Acesso acesso, TimeProvider relogio, CancellationToken ct)
    {
        var usuarioId = principal.UsuarioId();
        if (await acesso.BolaoAsync(id, usuarioId, ct) is not { } acessoAoBolao)
            return Acesso.BolaoNaoEncontrado();
        var bolao = acessoAoBolao.Bolao;

        if (req.Jogos is not { Length: > 0 } pedidos)
            return new Validacao().Erro("jogos", "Informe ao menos um jogo.").Resultado();
        if (pedidos.Length > LeitorDePlanilha.MaximoDeLinhas)
            return new Validacao().Erro("jogos", $"No máximo {LeitorDePlanilha.MaximoDeLinhas} jogos por vez.").Resultado();
        if (pedidos.Any(j => j?.Dezenas is null))
            return new Validacao().Erro("jogos", "Todo jogo precisa das dezenas.").Resultado();

        var agora = relogio.GetUtcNow();
        if (await ResultadoDoBolao.TravaDosJogosAsync(db, bolao, agora, ct) is { } travado)
            return travado;

        var participantes = await ParticipantesAsync(db, id, ct);
        var permitidos = QuemPodeReceber(participantes, acessoAoBolao, usuarioId).Select(p => p.ParticipacaoId).ToHashSet();
        if (permitidos.Count == 0)
            return SemParticipante();
        if (pedidos.Any(j => !permitidos.Contains(j.ParticipacaoId)))
        {
            return acessoAoBolao.PodeOrganizar
                ? Problemas.Regra("participante_nao_encontrado", "Um dos jogos é de alguém que não participa do bolão.")
                : Problemas.SemPermissao("Só um organizador pode cadastrar jogos de outras pessoas.");
        }

        var chaves = await JogosEndpoints.ChavesDoBolaoAsync(db, id, excetoJogoId: null, ct);
        var existentes = chaves.Count;
        var proximoNumero = await JogosEndpoints.ProximoNumeroAsync(db, id, ct);
        var resultado = new List<JogoDoLoteResponse>();

        foreach (var pedido in pedidos)
        {
            var validacao = ValidadorDeJogo.Validar(pedido.Dezenas!, bolao.DezenasPorJogo, bolao.PrazoParaJogos, agora, chaves);
            if (!validacao.Valido)
            {
                resultado.Add(new(pedido.Linha, null, validacao.Erros.Select(e => e.ToString()).ToArray()));
                continue;
            }

            chaves.Add(validacao.Chave!);
            var jogo = new Jogo(id, pedido.ParticipacaoId, proximoNumero++, pedido.Dezenas!, bolao.DezenasPorJogo, agora);
            db.Jogos.Add(jogo);
            resultado.Add(new(pedido.Linha, jogo.Id, []));
        }

        BolaoDoGrupo.GarantirQueJogosCabem(existentes, chaves.Count - existentes);
        await db.SaveChangesAsync(ct);
        return Results.Ok(resultado);
    }

    private static Task<Participante[]> ParticipantesAsync(BolaoDbContext db, Guid bolaoId, CancellationToken ct) =>
        db.Participacoes
            .Where(p => p.BolaoId == bolaoId)
            .Select(p => new Participante(p.Id, p.UsuarioId, p.Nome ?? db.Users.Where(u => u.Id == p.UsuarioId).Select(u => u.Nome).FirstOrDefault() ?? "",
                db.Users.Where(u => u.Id == p.UsuarioId).Select(u => u.UserName).FirstOrDefault()))
            .ToArrayAsync(ct);

    /// <summary>Nome e usuário; quem não tem conta só tem o nome.</summary>
    private static string[] NomesDe(Participante p) => p.Usuario is null ? [p.Nome] : [p.Nome, p.Usuario];

    private static Participante[] QuemPodeReceber(Participante[] participantes, BolaoComPapel acesso, Guid usuarioId) =>
        acesso.PodeOrganizar ? participantes : participantes.Where(p => p.UsuarioId == usuarioId).ToArray();

    private static int[]? LerIndices(string texto, int quantidadeDeColunas)
    {
        var indices = new List<int>();
        foreach (var parte in texto.Split(','))
        {
            if (!int.TryParse(parte, NumberStyles.None, CultureInfo.InvariantCulture, out var indice) || indice >= quantidadeDeColunas)
                return null;
            indices.Add(indice);
        }
        return indices.Distinct().Order().ToArray();
    }

    private static ColunaResponse[] DescreverColunas(Tabela tabela, IReadOnlyList<int> dezenas)
    {
        var cabecalho = dezenas.Count == 0 ? null : DeteccaoDeColunas.LinhaDoCabecalho(tabela, dezenas);

        return Enumerable.Range(0, tabela.QuantidadeDeColunas)
            .Select(c => new ColunaResponse(
                c, Letra(c),
                cabecalho is { } l ? Valor(tabela.Linhas[l], c) : null,
                tabela.Linhas.Skip((cabecalho ?? -1) + 1).Select(linha => Valor(linha, c)).FirstOrDefault(v => v is not null)))
            .Where(c => c.Titulo is not null || c.Exemplo is not null)
            .ToArray();

        static string? Valor(string[] linha, int coluna)
        {
            if (coluna >= linha.Length || string.IsNullOrWhiteSpace(linha[coluna]))
                return null;
            return linha[coluna].Length > 40 ? linha[coluna][..40] + "…" : linha[coluna];
        }
    }

    /// <summary>0 → A, 25 → Z, 26 → AA, como no Excel.</summary>
    private static string Letra(int indice) =>
        indice < 26 ? ((char)('A' + indice)).ToString() : Letra(indice / 26 - 1) + (char)('A' + indice % 26);

    private static IResult ArquivoInvalido(string mensagem) => new Validacao().Erro("arquivo", mensagem).Resultado();

    private static IResult SemParticipante() =>
        Problemas.Regra("participacao_necessaria", "Entre no bolão antes de importar jogos.");
}
