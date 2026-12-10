/**
 * O login devolve o token, então só pode passar por /api/sessao, que o guarda no cookie. A Api ignora maiúsculas e barra no
 * fim, e o fetch resolve "." e "..": compara o endereço como ele vai chegar lá, não como foi escrito.
 */
export function ehLoginDireto(rota: string): boolean {
  return new URL(rota, "https://api.invalid/").pathname.replace(/\/+$/, "").toLowerCase() === "/auth/login";
}
