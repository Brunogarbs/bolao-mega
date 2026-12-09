export interface MensagemDeEmail {
  para: string;
  assunto: string;
  corpo: string;
  html?: string;
}

const TAMANHO_MAXIMO = 100_000;

/** Confere o pedido de envio que veio da Api. Nulo se não servir. Um destinatário só, sem quebra de linha no cabeçalho. */
export function lerMensagemDeEmail(dados: unknown): MensagemDeEmail | null {
  if (typeof dados !== "object" || dados === null) return null;
  const { para, assunto, corpo, html } = dados as Record<string, unknown>;
  if (typeof para !== "string" || para.length > 254 || !/^[^\s@,;<>"]+@[^\s@,;<>"]+$/.test(para)) return null;
  if (typeof assunto !== "string" || assunto.length === 0 || assunto.length > 200 || /[\r\n]/.test(assunto)) return null;
  if (typeof corpo !== "string" || corpo.length === 0 || corpo.length > TAMANHO_MAXIMO) return null;
  if (html !== undefined && html !== null && (typeof html !== "string" || html.length > TAMANHO_MAXIMO)) return null;
  return { para, assunto, corpo, html: html ? (html as string) : undefined };
}
