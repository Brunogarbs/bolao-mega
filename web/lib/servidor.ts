import "server-only";

/** Nome do cookie httpOnly que guarda o JWT da Api. O JavaScript do navegador nunca vê o token. */
export const COOKIE_DA_SESSAO = "bolao_sessao";

/** Endereço da Api .NET, só no servidor (variável API_URL). */
export function urlDaApi(): string {
  const url = process.env.API_URL;
  if (!url) throw new Error("API_URL não configurada (veja web/.env.example).");
  return url.replace(/\/$/, "");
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

export function respostaDeErro(status: number, codigo: string, detalhe: string): Response {
  return Response.json({ status, codigo, detail: detalhe }, { status, headers: { "content-type": "application/problem+json" } });
}
