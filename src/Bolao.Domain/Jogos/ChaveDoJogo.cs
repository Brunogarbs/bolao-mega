namespace Bolao.Domain.Jogos;

public static class ChaveDoJogo
{
    /// <summary>
    /// Chave que identifica o jogo independentemente da ordem: dezenas ordenadas, com dois dígitos,
    /// separadas por hífen (ex.: "04-08-15-16-23-42"). Equivale à coluna "Chave (auto)" da planilha
    /// e alimenta o índice único (BolaoId, Chave) no banco.
    /// </summary>
    public static string Gerar(IEnumerable<int> dezenas) =>
        string.Join('-', dezenas.Order().Select(d => d.ToString("00")));
}
