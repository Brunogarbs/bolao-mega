// Endereço que não existe: serve só para resolver o caminho como o navegador faria.
const BASE = "https://bolao.invalid";

/**
 * Para onde ir depois do login. Só aceita caminho do próprio site: o navegador ignora tabulações e trata "\" como "/",
 * então olhar o começo do texto não basta para barrar um link que leva a uma cópia do site.
 */
export function destinoSeguro(voltar: string | null): string {
  try {
    const url = new URL(voltar ?? "/", BASE);
    const caminho = url.pathname + url.search + url.hash;
    // "/.//outro.site" fica no site, mas o caminho que sobra ("//outro.site") sairia dele.
    return url.origin === BASE && !caminho.startsWith("//") ? caminho : "/";
  } catch {
    return "/";
  }
}
