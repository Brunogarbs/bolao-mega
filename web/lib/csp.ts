/**
 * O que a página pode carregar e para onde pode mandar dados: só o próprio site. Os scripts embutidos continuam liberados
 * ('unsafe-inline') porque o Next os usa para iniciar as páginas estáticas; proibi-los exigiria gerar cada página na hora.
 * Mesmo assim, um script injetado não consegue buscar código de fora nem enviar dados por fetch, imagem ou formulário.
 * `comWasm` é só para o leitor de bilhetes, que roda isolado em um worker: as páginas não precisam.
 */
export function politicaDeConteudo(desenvolvimento: boolean, comWasm = false): string {
  return [
    "default-src 'self'",
    // O modo de desenvolvimento do React e do Turbopack precisa de eval e de WebSocket.
    `script-src 'self' 'unsafe-inline'${desenvolvimento ? " 'unsafe-eval'" : ""}${comWasm ? " 'wasm-unsafe-eval'" : ""}`,
    `connect-src 'self'${desenvolvimento ? " ws:" : ""}`,
    "style-src 'self' 'unsafe-inline'",
    "img-src 'self' blob: data:",
    "object-src 'none'",
    "base-uri 'self'",
    "form-action 'self'",
    "frame-ancestors 'none'",
  ].join("; ");
}
