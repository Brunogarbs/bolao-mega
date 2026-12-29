using Bolao.Domain.Comprovantes;

namespace Bolao.Api.Boloes;

/// <summary>Seção "Bilhetes" da configuração.</summary>
public sealed class OpcoesDosBilhetes
{
    public const string Secao = "Bilhetes";

    /// <summary>Bolões liberados para guardar outra quantidade de bilhetes, pelo Id em minúsculas. O limite em MB continua o mesmo.</summary>
    /// <remarks>A chave é texto porque a configuração ignora, sem erro, dicionário com chave <see cref="Guid"/>.</remarks>
    public Dictionary<string, int> MaximoPorBolao { get; set; } = [];

    public int MaximoDo(Guid bolaoId) => MaximoPorBolao.GetValueOrDefault(bolaoId.ToString(), Comprovante.MaximoPorBolao);
}
