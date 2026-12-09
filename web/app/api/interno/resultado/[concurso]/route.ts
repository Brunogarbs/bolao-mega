import { pedidoDaApi, respostaDeErro } from "@/lib/servidor";

const PORTAL = "https://servicebus2.caixa.gov.br/portaldeloterias/api/megasena/";

/**
 * Repassa a consulta ao portal da Caixa, porque ela pode recusar servidores de fora do Brasil e o site roda em São
 * Paulo. Só a Api chama, com o segredo, e é ela que interpreta e confere a resposta.
 */
export async function GET(request: Request, { params }: { params: Promise<{ concurso: string }> }) {
  if (!pedidoDaApi(request)) return respostaDeErro(401, "nao_autorizado", "Não autorizado.");

  const { concurso } = await params;
  if (!/^[1-9]\d{0,9}$/.test(concurso)) return respostaDeErro(400, "concurso_invalido", "Concurso inválido.");

  try {
    const resposta = await fetch(PORTAL + concurso, {
      headers: { "user-agent": "BolaoMega/1.0" },
      cache: "no-store",
      redirect: "error",
      signal: AbortSignal.timeout(20_000),
    });
    return new Response(await resposta.text(), { status: resposta.status, headers: { "content-type": "application/json" } });
  } catch (erro) {
    console.error(`A Caixa não respondeu: ${(erro as Error).name}`);
    return respostaDeErro(502, "caixa_indisponivel", "A Caixa não respondeu.");
  }
}
