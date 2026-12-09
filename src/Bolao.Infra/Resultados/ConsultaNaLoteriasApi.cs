using System.Globalization;
using System.Text.Json;
using Bolao.Domain.Comum;
using Bolao.Domain.Conferencia;
using Bolao.Domain.Resultados;
using Microsoft.Extensions.Logging;

namespace Bolao.Infra.Resultados;

/// <summary>
/// Loterias API (github.com/guto-alves/loterias-api): serviço gratuito de terceiro que republica os resultados da
/// Caixa. Não é oficial: pode atrasar, cair ou errar. Só recebe o número do concurso.
/// </summary>
/// <param name="http">Já aponta para onde basta acrescentar o número do concurso.</param>
internal sealed class ConsultaNaLoteriasApi(HttpClient http, ILogger<ConsultaNaLoteriasApi> logger) : IConsultaDeResultados
{
    public const string Endereco = "https://loteriascaixa-api.herokuapp.com/api/megasena/";

    public async Task<ResultadoConsultado> ConsultarAsync(int concurso)
    {
        try
        {
            using var resposta = await http.GetAsync(concurso.ToString(CultureInfo.InvariantCulture));
            var consultado = Ler(await resposta.Content.ReadAsStringAsync(), concurso);
            if (consultado.Situacao == SituacaoDaConsulta.Falhou)
                logger.LogWarning("Resposta inesperada da Loterias API para o concurso {Concurso}: HTTP {Status}.", concurso, (int)resposta.StatusCode);
            return consultado;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            logger.LogWarning(ex, "Não foi possível consultar o concurso {Concurso} na Loterias API.", concurso);
            return ResultadoConsultado.Falhou;
        }
    }

    internal static ResultadoConsultado Ler(string corpo, int concurso)
    {
        try
        {
            using var json = JsonDocument.Parse(corpo);
            var raiz = json.RootElement;
            // O 404 só vale quando é o serviço respondendo, não uma página de erro da hospedagem dele.
            if (raiz.TryGetProperty("status", out var status))
                return status.GetInt32() == 404 ? ResultadoConsultado.NaoSorteado : ResultadoConsultado.Falhou;

            if (raiz.GetProperty("concurso").GetInt32() != concurso || raiz.GetProperty("loteria").GetString() != "megasena")
                return ResultadoConsultado.Falhou;

            var dezenas = raiz.GetProperty("dezenas").EnumerateArray()
                .Select(d => int.Parse(d.GetString()!, NumberStyles.None, CultureInfo.InvariantCulture));
            // Sem a data não dá para saber se o sorteio foi antes do prazo do bolão: a resposta não serve.
            var data = DateOnly.ParseExact(raiz.GetProperty("data").GetString()!, "dd/MM/yyyy", CultureInfo.InvariantCulture);
            return new ResultadoConsultado(SituacaoDaConsulta.Encontrado, new DezenasSorteadas(dezenas).Dezenas, data, FonteDoResultado.Reserva);
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or FormatException or OverflowException or ArgumentNullException or RegraDeNegocioException)
        {
            return ResultadoConsultado.Falhou;
        }
    }
}

/// <summary>Pergunta à Caixa; só se ela não responder direito, à reserva.</summary>
internal sealed class ConsultaComReserva(IConsultaDeResultados caixa, IConsultaDeResultados reserva) : IConsultaDeResultados
{
    public async Task<ResultadoConsultado> ConsultarAsync(int concurso)
    {
        var oficial = await caixa.ConsultarAsync(concurso);
        return oficial.Situacao == SituacaoDaConsulta.Falhou ? await reserva.ConsultarAsync(concurso) : oficial;
    }
}
