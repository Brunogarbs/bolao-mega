using Bolao.Domain.Resultados;

namespace Bolao.Infra.Resultados;

public enum SituacaoDaConsulta
{
    Encontrado,
    /// <summary>A fonte respondeu que o concurso ainda não tem resultado.</summary>
    NaoSorteado,
    /// <summary>Nenhuma fonte respondeu, ou recusou ou mudou o formato.</summary>
    Falhou,
}

public sealed record ResultadoConsultado(SituacaoDaConsulta Situacao, IReadOnlyList<int> Dezenas, DateOnly? DataDoSorteio, FonteDoResultado Fonte = FonteDoResultado.Api)
{
    public static readonly ResultadoConsultado NaoSorteado = new(SituacaoDaConsulta.NaoSorteado, [], null);
    public static readonly ResultadoConsultado Falhou = new(SituacaoDaConsulta.Falhou, [], null);
}

/// <summary>Resultado da Mega-Sena, da Caixa ou da reserva (ver <see cref="ResultadoConsultado.Fonte"/>). A Mega da Virada é um concurso dela, com a mesma numeração.</summary>
public interface IConsultaDeResultados
{
    /// <summary>Nunca lança por causa da fonte: devolve <see cref="SituacaoDaConsulta.Falhou"/>.</summary>
    Task<ResultadoConsultado> ConsultarAsync(int concurso);
}
