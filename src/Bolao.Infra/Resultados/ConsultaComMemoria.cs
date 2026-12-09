namespace Bolao.Infra.Resultados;

/// <summary>
/// Guarda cada resposta por alguns minutos e junta os pedidos simultâneos: depois do sorteio a turma toda abre a
/// conferência ao mesmo tempo, e a fonte recebe uma consulta só.
/// </summary>
internal sealed class ConsultaComMemoria(IConsultaDeResultados fonte, TimeProvider relogio) : IConsultaDeResultados
{
    public static readonly TimeSpan Validade = TimeSpan.FromMinutes(5);
    private const int MaximoAntesDeLimpar = 500;

    private readonly Dictionary<int, (DateTimeOffset Quando, Task<ResultadoConsultado> Consulta)> _consultas = [];

    public Task<ResultadoConsultado> ConsultarAsync(int concurso)
    {
        var agora = relogio.GetUtcNow();
        lock (_consultas)
        {
            if (_consultas.TryGetValue(concurso, out var ultima) && agora - ultima.Quando < Validade)
                return ultima.Consulta;

            if (_consultas.Count >= MaximoAntesDeLimpar)
                foreach (var (chave, antiga) in _consultas)
                    if (agora - antiga.Quando >= Validade)
                        _consultas.Remove(chave);

            var consulta = fonte.ConsultarAsync(concurso);
            _consultas[concurso] = (agora, consulta);
            return consulta;
        }
    }
}
