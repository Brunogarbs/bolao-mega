import "server-only";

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
