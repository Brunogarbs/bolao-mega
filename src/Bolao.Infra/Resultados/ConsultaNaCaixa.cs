using System.Globalization;
using System.Text.Json;
using Bolao.Domain.Comum;
using Bolao.Domain.Conferencia;
using Microsoft.Extensions.Logging;

namespace Bolao.Infra.Resultados;

/// <summary>
/// Portal de loterias da Caixa. O endereço é público, mas não documentado: pode mudar ou recusar (recusa
/// servidores de hospedagem), e aí vale a reserva ou o que o organizador digitar. Não disfarça quem é nem insiste se for recusado.
/// </summary>
/// <param name="http">Já aponta para onde basta acrescentar o número do concurso: a Caixa ou o site, que repassa.</param>
internal sealed class ConsultaNaCaixa(HttpClient http, ILogger<ConsultaNaCaixa> logger) : IConsultaDeResultados
{
    public const string Endereco = "https://servicebus2.caixa.gov.br/portaldeloterias/api/megasena/";
    /// <summary>No site: repassa a resposta da Caixa como veio.</summary>
    public const string CaminhoNoSite = "api/interno/resultado/";

    /// <param name="endereco">Termina em barra: basta acrescentar o concurso.</param>
    public static HttpClient CriarClienteDireto(string endereco = Endereco)
    {
        var http = new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false, PooledConnectionLifetime = TimeSpan.FromMinutes(5) })
        {
            BaseAddress = new Uri(endereco),
            Timeout = TimeSpan.FromSeconds(20),
            MaxResponseContentBufferSize = 1_000_000,
        };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("BolaoMega/1.0");
        return http;
    }

    public async Task<ResultadoConsultado> ConsultarAsync(int concurso)
    {
        try
        {
            using var resposta = await http.GetAsync(concurso.ToString(CultureInfo.InvariantCulture));
            var consultado = Ler(await resposta.Content.ReadAsStringAsync(), concurso);
            if (consultado.Situacao == SituacaoDaConsulta.Falhou)
                logger.LogWarning("Resposta inesperada da Caixa para o concurso {Concurso}: HTTP {Status}.", concurso, (int)resposta.StatusCode);
            return consultado;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            logger.LogWarning(ex, "Não foi possível consultar o concurso {Concurso} na Caixa.", concurso);
            return ResultadoConsultado.Falhou;
        }
    }

    internal static ResultadoConsultado Ler(string corpo, int concurso)
    {
        try
        {
            using var json = JsonDocument.Parse(corpo);
            var raiz = json.RootElement;
            // Concurso sem resultado vem como HTTP 500, com o 404 de verdade escrito dentro da mensagem.
            if (raiz.TryGetProperty("exceptionMessage", out var erro))
                return erro.GetString()?.Contains("\"StatusCode\":404", StringComparison.Ordinal) == true
                    ? ResultadoConsultado.NaoSorteado
                    : ResultadoConsultado.Falhou;

            if (raiz.GetProperty("numero").GetInt32() != concurso || raiz.GetProperty("tipoJogo").GetString() != "MEGA_SENA")
                return ResultadoConsultado.Falhou;

            var dezenas = raiz.GetProperty("listaDezenas").EnumerateArray()
                .Select(d => int.Parse(d.GetString()!, NumberStyles.None, CultureInfo.InvariantCulture));
            var data = raiz.TryGetProperty("dataApuracao", out var apuracao)
                && DateOnly.TryParseExact(apuracao.GetString(), "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dia)
                    ? dia
                    : (DateOnly?)null;
            return new ResultadoConsultado(SituacaoDaConsulta.Encontrado, new DezenasSorteadas(dezenas).Dezenas, data);
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or FormatException or OverflowException or ArgumentNullException or RegraDeNegocioException)
        {
            return ResultadoConsultado.Falhou;
        }
    }
}
