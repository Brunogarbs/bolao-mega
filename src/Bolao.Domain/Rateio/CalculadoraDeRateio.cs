using Bolao.Domain.Comum;

namespace Bolao.Domain.Rateio;

public sealed record ParticipanteNoRateio(Guid ParticipacaoId, bool Pagou);

public sealed record ParteDoRateio(Guid ParticipacaoId, decimal Valor);

/// <param name="ValorPorPessoa">Parte de cada pagante, truncada no centavo.</param>
/// <param name="Sobra">Centavos que restam após truncar; o organizador decide o destino.</param>
/// <param name="NaoPagantes">Participações que ficaram fora do rateio por não terem pago.</param>
public sealed record ResultadoDoRateio(
    decimal ValorTotalRecebido,
    int Pagantes,
    decimal ValorPorPessoa,
    IReadOnlyList<ParteDoRateio> Partes,
    decimal Sobra,
    IReadOnlyList<Guid> NaoPagantes);

public static class CalculadoraDeRateio
{
    /// <summary>
    /// Divide o valor total recebido (já líquido) igualmente entre quem pagou.
    /// Por ora todo bolão tem valor único por pessoa (sem cotas múltiplas ou fracionadas),
    /// então todos os pagantes recebem a mesma parte, truncada no centavo.
    /// </summary>
    public static ResultadoDoRateio Calcular(decimal valorTotalRecebido, IEnumerable<ParticipanteNoRateio> participantes)
    {
        ArgumentNullException.ThrowIfNull(participantes);
        var lista = participantes.ToList();

        if (valorTotalRecebido < 0)
            throw new RegraDeNegocioException("O valor recebido não pode ser negativo.");
        if (!Dinheiro.EstaEmCentavos(valorTotalRecebido))
            throw new RegraDeNegocioException("O valor recebido deve ter no máximo duas casas decimais.");
        if (lista.Select(p => p.ParticipacaoId).Distinct().Count() != lista.Count)
            throw new RegraDeNegocioException("Participação repetida no rateio.");

        var pagantes = lista.Where(p => p.Pagou).ToList();
        if (pagantes.Count == 0)
            throw new RegraDeNegocioException("Não há participantes pagantes para ratear o prêmio.");

        var valorPorPessoa = Dinheiro.TruncarNoCentavo(valorTotalRecebido / pagantes.Count);

        return new ResultadoDoRateio(
            ValorTotalRecebido: valorTotalRecebido,
            Pagantes: pagantes.Count,
            ValorPorPessoa: valorPorPessoa,
            Partes: pagantes.Select(p => new ParteDoRateio(p.ParticipacaoId, valorPorPessoa)).ToList(),
            Sobra: valorTotalRecebido - valorPorPessoa * pagantes.Count,
            NaoPagantes: lista.Where(p => !p.Pagou).Select(p => p.ParticipacaoId).ToList());
    }
}
