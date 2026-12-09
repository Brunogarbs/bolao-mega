import "server-only";
import { createHash, timingSafeEqual } from "node:crypto";

/** Nome do cookie httpOnly que guarda o JWT da Api. O JavaScript do navegador nunca vê o token. */
export const COOKIE_DA_SESSAO = "bolao_sessao";

/** Endereço da Api .NET, só no servidor (variável API_URL). */
export function urlDaApi(): string {
  const url = process.env.API_URL;
  if (!url) throw new Error("API_URL não configurada (veja web/.env.example).");
  return url.replace(/\/$/, "");
}

/**
 * Diz à Api o IP de quem está no navegador, para o limite de tentativas valer por pessoa e não para o site todo.
 * A Api só acredita com o segredo. Confia no x-real-ip/x-forwarded-for, que a Vercel sobrescreve; em outra
 * hospedagem, confira se o proxy faz o mesmo.
 */
export function cabecalhosDoCliente(request: Request): Record<string, string> {
  const segredo = process.env.SEGREDO_DO_FRONT;
  const ip = request.headers.get("x-real-ip") ?? request.headers.get("x-forwarded-for")?.split(",")[0].trim();
  return segredo && ip ? { "x-segredo-do-front": segredo, "x-cliente-ip": ip } : {};
}

/** Rotas /api/interno: só a Api chama, provando com o segredo combinado. Sem segredo configurado, ninguém entra. */
export function pedidoDaApi(request: Request): boolean {
  const segredo = process.env.SEGREDO_DO_FRONT ?? "";
  return segredo.length >= 32 && iguais(request.headers.get("x-segredo-do-front") ?? "", segredo);
}

/** Compara sem revelar, pelo tempo, quantos caracteres acertaram. */
function iguais(a: string, b: string): boolean {
  const resumo = (texto: string) => createHash("sha256").update(texto).digest();
  return timingSafeEqual(resumo(a), resumo(b));
}

export function opcoesDoCookie(expiraEm: Date) {
  return {
    httpOnly: true,
    secure: process.env.NODE_ENV === "production",
    sameSite: "lax" as const,
    path: "/",
    expires: expiraEm,
  };
}

/**
 * Proteção contra CSRF para requisições que alteram dados: além do cookie SameSite=Lax,
 * exige que o Origin (quando o navegador o envia) seja o próprio site.
 */
export function origemPermitida(request: Request): boolean {
  const origem = request.headers.get("origin");
  if (!origem) return true;
  try {
    return new URL(origem).host === request.headers.get("host");
  } catch {
    return false;
  }
}

/**
 * Chama a Api. Se ela não responder, ou se quem responder for a hospedagem (página HTML de "iniciando" ou de erro),
 * devolve um erro no formato da Api em vez de deixar a tela quebrar ao ler o JSON.
 */
export async function chamarApi(rota: string, opcoes: RequestInit): Promise<Response> {
  let resposta: Response;
  try {
    resposta = await fetch(`${urlDaApi()}/${rota}`, { ...opcoes, cache: "no-store", redirect: "manual" });
  } catch {
    return respostaDeErro(502, "api_indisponivel", "Não foi possível falar com o servidor. Tente de novo em instantes.");
  }
  return resposta.headers.get("content-type")?.startsWith("text/html")
    ? respostaDeErro(503, "api_acordando", "O servidor está acordando. Tente de novo em 1 minuto.")
    : resposta;
}

export function respostaDeErro(status: number, codigo: string, detalhe: string): Response {
  return Response.json({ status, codigo, detail: detalhe }, { status, headers: { "content-type": "application/problem+json" } });
}
