import { cookies } from "next/headers";
import { cabecalhosDoCliente, chamarApi, COOKIE_DA_SESSAO, opcoesDoCookie, origemPermitida, respostaDeErro } from "@/lib/servidor";

/** Login: chama a Api, guarda o token num cookie httpOnly e devolve só os dados do usuário. */
export async function POST(request: Request) {
  if (!origemPermitida(request)) return respostaDeErro(403, "origem_invalida", "Origem não permitida.");

  const resposta = await chamarApi("auth/login", {
    method: "POST",
    headers: { accept: "application/json", "content-type": "application/json", ...cabecalhosDoCliente(request) },
    body: await request.text(),
  });

  if (!resposta.ok) {
    return new Response(await resposta.text(), {
      status: resposta.status,
      headers: { "content-type": resposta.headers.get("content-type") ?? "application/json" },
    });
  }

  const { token, expiraEm, usuario } = (await resposta.json()) as { token: string; expiraEm: string; usuario: unknown };
  (await cookies()).set(COOKIE_DA_SESSAO, token, opcoesDoCookie(new Date(expiraEm)));
  return Response.json({ usuario, expiraEm }, { headers: { "cache-control": "private, no-store" } });
}

/** Logout: apaga o cookie. */
export async function DELETE(request: Request) {
  if (!origemPermitida(request)) return respostaDeErro(403, "origem_invalida", "Origem não permitida.");
  (await cookies()).delete(COOKIE_DA_SESSAO);
  return new Response(null, { status: 204 });
}
