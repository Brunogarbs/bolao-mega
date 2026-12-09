using Bolao.Domain.Loterias;

namespace Bolao.Domain.Boloes;

/// <summary>O que o organizador define ao criar o bolão e pode corrigir depois.</summary>
public sealed record DadosDoBolao(
    string Nome,
    Loteria Loteria,
    int Concurso,
    int DezenasPorJogo,
    decimal PrecoDaApostaSimples,
    decimal ValorPorPessoa,
    DateTimeOffset PrazoParaJogos,
    DateTimeOffset PrazoParaPagamento,
    bool ApareceNaBusca = false);
