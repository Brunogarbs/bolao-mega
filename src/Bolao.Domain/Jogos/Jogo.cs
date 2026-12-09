using Bolao.Domain.Comum;

namespace Bolao.Domain.Jogos;

/// <summary>
/// Um jogo cadastrado por um participante. Pertence à participação; o BolaoId é desnormalizado
/// para os índices únicos (BolaoId, Chave) e (BolaoId, Numero).
/// A validação completa (modalidade, prazo, repetido) é feita antes por <see cref="ValidadorDeJogo"/>;
/// aqui só se garantem invariantes que nenhum jogo gravado pode violar.
/// </summary>
public sealed class Jogo : Entidade
{
    public Guid BolaoId { get; private init; }
    public Guid ParticipacaoId { get; private init; }

    /// <summary>Número sequencial do jogo no bolão (usado no desempate da conferência).</summary>
    public int Numero { get; private init; }

    /// <summary>Dezenas em ordem crescente.</summary>
    public int[] Dezenas { get; private set; } = [];
    public string Chave { get; private set; } = null!;

    public Guid? CopiadoDeJogoId { get; private init; }
    public DateTimeOffset CriadoEm { get; private init; }
    public DateTimeOffset AtualizadoEm { get; private set; }

    private Jogo() { }

    public Jogo(Guid bolaoId, Guid participacaoId, int numero, IEnumerable<int> dezenas, int dezenasPorJogo, DateTimeOffset agora, Guid? copiadoDeJogoId = null)
    {
        if (numero <= 0)
            throw new ArgumentOutOfRangeException(nameof(numero), "O número do jogo deve ser positivo.");

        BolaoId = bolaoId;
        ParticipacaoId = participacaoId;
        Numero = numero;
        CopiadoDeJogoId = copiadoDeJogoId;
        CriadoEm = agora;
        DefinirDezenas(dezenas, dezenasPorJogo, agora);
    }

    public void AlterarDezenas(IEnumerable<int> dezenas, int dezenasPorJogo, DateTimeOffset agora) =>
        DefinirDezenas(dezenas, dezenasPorJogo, agora);

    private void DefinirDezenas(IEnumerable<int> dezenas, int dezenasPorJogo, DateTimeOffset agora)
    {
        var ordenadas = dezenas.Order().ToArray();

        if (!MegaSena.QuantidadeDeDezenasPorJogoValida(dezenasPorJogo))
            throw new ArgumentOutOfRangeException(nameof(dezenasPorJogo));
        // Um bolão só tem jogos de um tamanho.
        if (ordenadas.Length != dezenasPorJogo)
            throw new RegraDeNegocioException($"Todos os jogos deste bolão têm {dezenasPorJogo} dezenas.");
        if (ordenadas.Any(d => !MegaSena.DezenaValida(d)))
            throw new RegraDeNegocioException($"As dezenas devem estar entre {MegaSena.MenorDezena} e {MegaSena.MaiorDezena}.");
        if (ordenadas.Distinct().Count() != ordenadas.Length)
            throw new RegraDeNegocioException("O jogo não pode ter dezenas repetidas.");

        Dezenas = ordenadas;
        Chave = ChaveDoJogo.Gerar(ordenadas);
        AtualizadoEm = agora;
    }
}
