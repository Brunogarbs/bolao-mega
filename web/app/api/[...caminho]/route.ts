import { cookies } from "next/headers";
import { cabecalhosDoCliente, COOKIE_DA_SESSAO, origemPermitida, respostaDeErro, urlDaApi } from "@/lib/servidor";

/**
 * Proxy para a Api .NET (Backend for Frontend): /api/<rota> → API_URL/<rota>, com o token do cookie
 * no Authorization. O navegador só fala com o próprio site, então não há CORS nem token exposto ao JS.
 */
async function encaminhar(request: Request, ctx: RouteContext<"/api/[...caminho]">): Promise<Response> {
  const { caminho } = await ctx.params;
  const rota = caminho.map(encodeURIComponent).join("/");

  // O login devolve o token: só pode passar por /api/sessao, que o guarda no cookie.
  if (rota === "auth/login") return respostaDeErro(404, "nao_encontrado", "Use /api/sessao para entrar.");

  const metodo = request.method.toUpperCase();
  if (metodo !== "GET" && metodo !== "HEAD" && !origemPermitida(request))
    return respostaDeErro(403, "origem_invalida", "Origem não permitida.");

  const cabecalhos = new Headers({ accept: "application/json", ...cabecalhosDoCliente(request) });
  const tipo = request.headers.get("content-type");
  if (tipo) cabecalhos.set("content-type", tipo);
  const token = (await cookies()).get(COOKIE_DA_SESSAO)?.value;
  if (token) cabecalhos.set("authorization", `Bearer ${token}`);

  const corpo = metodo === "GET" || metodo === "HEAD" ? undefined : await request.arrayBuffer();
  const { search } = new URL(request.url);

  let resposta: Response;
  try {
    resposta = await fetch(`${urlDaApi()}/${rota}${search}`, {
      method: metodo,
      headers: cabecalhos,
      body: corpo && corpo.byteLength > 0 ? corpo : undefined,
      cache: "no-store",
      redirect: "manual",
    });
  } catch {
    return respostaDeErro(502, "api_indisponivel", "Não foi possível falar com o servidor. Tente de novo em instantes.");
  }

  const vazio = resposta.status === 204 || resposta.status === 304;
  return new Response(vazio ? null : await resposta.arrayBuffer(), {
    status: resposta.status,
    headers: { "content-type": resposta.headers.get("content-type") ?? "application/json" },
  });
}

export const GET = encaminhar;
export const POST = encaminhar;
export const PUT = encaminhar;
export const PATCH = encaminhar;
export const DELETE = encaminhar;
