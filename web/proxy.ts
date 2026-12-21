import { NextResponse, type NextRequest } from "next/server";
import { destinoSeguro } from "@/lib/destino";

const COOKIE_DA_SESSAO = "bolao_sessao";

/** Telas abertas a quem não está logado. */
const PUBLICAS = ["/entrar", "/cadastro", "/confirmar-email", "/esqueci-senha", "/redefinir-senha", "/privacidade", "/ajuda"];

/**
 * Checagem otimista: sem cookie de sessão, manda para o login guardando o destino (ex.: link de convite).
 * A autorização de verdade é da Api; se o token expirou, a Api responde 401 e o front volta ao login.
 */
export function proxy(request: NextRequest) {
  const { pathname, search } = request.nextUrl;
  const logado = request.cookies.has(COOKIE_DA_SESSAO);
  const publica = PUBLICAS.some((p) => pathname === p || pathname.startsWith(`${p}/`));

  if (!logado && !publica) {
    const url = new URL("/entrar", request.url);
    url.searchParams.set("voltar", pathname + search);
    return NextResponse.redirect(url);
  }

  // Já logado (ex.: confirmou o e-mail em outra aba): segue para onde ia, como o convite.
  if (logado && (pathname === "/entrar" || pathname === "/cadastro")) {
    return NextResponse.redirect(new URL(destinoSeguro(request.nextUrl.searchParams.get("voltar")), request.url));
  }

  return NextResponse.next();
}

export const config = {
  // Tudo, menos a Api interna, arquivos do Next, ícones, o manifesto do PWA, o leitor de bilhetes e o vídeo de Como funciona (aberto a todos).
  matcher: ["/((?!api|_next/static|_next/image|icones|icon|apple-icon|favicon.ico|manifest.webmanifest|leitor/|videos/).*)"],
};
