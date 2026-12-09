using Bolao.Domain.Comum;
using Bolao.Domain.Jogos;
using Bolao.Domain.Loterias;
using Bolao.Domain.Pagamentos;

namespace Bolao.Domain.Boloes;

/// <summary>O bolão: um concurso jogado pelas pessoas do seu grupo, que é só dele ("Bolao" colide com o namespace raiz, daí o nome). Todos os jogos têm a mesma quantidade de dezenas e todos pagam o mesmo valor.</summary>
public sealed class BolaoDoGrupo : Entidade
{
    public const int TamanhoMaximoDoNome = 100;

    public Guid GrupoId { get; private init; }
    public string Nome { get; private set; } = null!;
    public Loteria Loteria { get; private init; }
    public int Concurso { get; private init; }
    public int DezenasPorJogo { get; private init; }
    public decimal PrecoDaApostaSimples { get; private init; }
    public decimal ValorPorPessoa { get; private init; }
    public DateTimeOffset PrazoParaJogos { get; private init; }
    public DateTimeOffset PrazoParaPagamento { get; private init; }
    public Guid CriadoPorId { get; private init; }
    public DateTimeOffset CriadoEm { get; private init; }

    /// <summary>Valor total recebido (líquido), informado pelo organizador depois do sorteio.</summary>
    public decimal? ValorDoPremio { get; private set; }
    public DateTimeOffset? PremioInformadoEm { get; private set; }

    public decimal PrecoPorJogo => PrecoDoJogo.Calcular(DezenasPorJogo, PrecoDaApostaSimples);

    private BolaoDoGrupo() { }

    public static BolaoDoGrupo Criar(
        Guid grupoId,
        string nome,
        Loteria loteria,
        int concurso,
        int dezenasPorJogo,
        decimal precoDaApostaSimples,
        decimal valorPorPessoa,
        DateTimeOffset prazoParaJogos,
        DateTimeOffset prazoParaPagamento,
        Guid criadoPorId,
        DateTimeOffset agora)
    {
        nome = nome?.Trim() ?? "";
        if (nome.Length == 0 || nome.Length > TamanhoMaximoDoNome)
            throw new RegraDeNegocioException($"O nome do bolão deve ter entre 1 e {TamanhoMaximoDoNome} caracteres.");
        if (concurso <= 0)
            throw new RegraDeNegocioException("Número do concurso inválido.");
        if (!MegaSena.QuantidadeDeDezenasPorJogoValida(dezenasPorJogo))
            throw new RegraDeNegocioException($"O bolão deve ter entre {MegaSena.MinimoDezenasPorJogo} e {MegaSena.MaximoDezenasPorJogo} dezenas por jogo.");
        if (precoDaApostaSimples <= 0 || !Dinheiro.EstaEmCentavos(precoDaApostaSimples))
            throw new RegraDeNegocioException("Preço da aposta simples inválido.");
        Arrecadacao.GarantirValorPorPessoa(valorPorPessoa);
        if (prazoParaJogos <= agora || prazoParaPagamento <= agora)
            throw new RegraDeNegocioException("Os prazos devem ser no futuro.");

        return new BolaoDoGrupo
        {
            GrupoId = grupoId,
            Nome = nome,
            Loteria = loteria,
            Concurso = concurso,
            DezenasPorJogo = dezenasPorJogo,
            PrecoDaApostaSimples = precoDaApostaSimples,
            ValorPorPessoa = valorPorPessoa,
            PrazoParaJogos = prazoParaJogos,
            PrazoParaPagamento = prazoParaPagamento,
            CriadoPorId = criadoPorId,
            CriadoEm = agora,
        };
    }

    public bool AceitaJogos(DateTimeOffset agora) => agora < PrazoParaJogos;

    /// <summary>Só quem criou o bolão pode excluí-lo; nem os admins podem.</summary>
    public bool PodeSerExcluidoPor(Guid usuarioId) => usuarioId == CriadoPorId;

    public void InformarPremio(decimal valorTotalRecebido, DateTimeOffset agora)
    {
        if (valorTotalRecebido < 0 || !Dinheiro.EstaEmCentavos(valorTotalRecebido))
            throw new RegraDeNegocioException("Valor do prêmio inválido.");

        ValorDoPremio = valorTotalRecebido;
        PremioInformadoEm = agora;
    }
}
