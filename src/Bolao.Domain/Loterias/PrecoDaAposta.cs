namespace Bolao.Domain.Loterias;

/// <summary>
/// Preço vigente da aposta simples por loteria (tabela de configuração; a Caixa reajusta).
/// O bolão copia esse valor ao ser criado, e o organizador pode sobrescrevê-lo.
/// </summary>
public sealed class PrecoDaAposta
{
    public Loteria Loteria { get; private init; }
    public decimal PrecoDaApostaSimples { get; private set; }
    public DateTimeOffset AtualizadoEm { get; private set; }

    private PrecoDaAposta() { }

    public PrecoDaAposta(Loteria loteria, decimal precoDaApostaSimples, DateTimeOffset agora)
    {
        Loteria = loteria;
        Atualizar(precoDaApostaSimples, agora);
    }

    public void Atualizar(decimal precoDaApostaSimples, DateTimeOffset agora)
    {
        if (precoDaApostaSimples <= 0)
            throw new ArgumentOutOfRangeException(nameof(precoDaApostaSimples), "O preço da aposta simples deve ser positivo.");

        PrecoDaApostaSimples = precoDaApostaSimples;
        AtualizadoEm = agora;
    }
}
