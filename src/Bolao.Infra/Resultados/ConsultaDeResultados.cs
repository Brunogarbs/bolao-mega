namespace Bolao.Infra.Resultados;

public enum SituacaoDaConsulta
{
    Encontrado,
    /// <summary>A Caixa respondeu que o concurso ainda não tem resultado.</summary>
    NaoSorteado,
    /// <summary>A Caixa não respondeu, recusou ou mudou o formato.</summary>
    Falhou,
}

public sealed record ResultadoConsultado(SituacaoDaConsulta Situacao, IReadOnlyList<int> Dezenas, DateOnly? DataDoSorteio)
{
    public static readonly ResultadoConsultado NaoSorteado = new(SituacaoDaConsulta.NaoSorteado, [], null);
    public static readonly ResultadoConsultado Falhou = new(SituacaoDaConsulta.Falhou, [], null);
}

/// <summary>Resultado oficial da Mega-Sena. A Mega da Virada é um concurso dela, com a mesma numeração.</summary>
public interface IConsultaDeResultados
{
    /// <summary>Nunca lança por causa da Caixa: devolve <see cref="SituacaoDaConsulta.Falhou"/>.</summary>
    Task<ResultadoConsultado> ConsultarAsync(int concurso);
}
