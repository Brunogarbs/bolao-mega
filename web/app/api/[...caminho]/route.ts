import { cookies } from "next/headers";
import { ehLoginDireto } from "@/lib/rotas";
import { cabecalhosDoCliente, chamarApi, COOKIE_DA_SESSAO, origemPermitida, respostaDeErro } from "@/lib/servidor";

/**
 * Proxy para a Api .NET (Backend for Frontend): /api/<rota> → API_URL/<rota>, com o token do cookie
 * no Authorization. O navegador só fala com o próprio site, então não há CORS nem token exposto ao JS.
 */
async function encaminhar(request: Request, ctx: RouteContext<"/api/[...caminho]">): Promise<Response> {
  const { caminho } = await ctx.params;
  const rota = caminho.map(encodeURIComponent).join("/");

  if (ehLoginDireto(rota)) return respostaDeErro(404, "nao_encontrado", "Use /api/sessao para entrar.");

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

  const resposta = await chamarApi(rota + search, {
    method: metodo,
    headers: cabecalhos,
    body: corpo && corpo.byteLength > 0 ? corpo : undefined,
  });

  // Sessão recusada (vencida, conta excluída): sem apagar o cookie, o proxy.ts mandaria o login de volta para o início, sem fim.
  if (resposta.status === 401 && token && !rota.startsWith("auth/")) (await cookies()).delete(COOKIE_DA_SESSAO);

  const vazio = resposta.status === 204 || resposta.status === 304;
  const devolvidos = new Headers({
    "content-type": resposta.headers.get("content-type") ?? "application/json",
    // Dados de uma pessoa: nem o navegador nem um intermediário guardam cópia.
    "cache-control": "private, no-store",
  });
  // Nome do arquivo, para quem salvar o bilhete.
  const disposicao = resposta.headers.get("content-disposition");
  if (disposicao) devolvidos.set("content-disposition", disposicao);
  return new Response(vazio ? null : await resposta.arrayBuffer(), { status: resposta.status, headers: devolvidos });
}

export const GET = encaminhar;
export const POST = encaminhar;
export const PUT = encaminhar;
export const PATCH = encaminhar;
export const DELETE = encaminhar;
