// Formatação para exibição (pt-BR, horário de Brasília).

const moeda = new Intl.NumberFormat("pt-BR", { style: "currency", currency: "BRL" });
const dataHora = new Intl.DateTimeFormat("pt-BR", { dateStyle: "short", timeStyle: "short", timeZone: "America/Sao_Paulo" });
const data = new Intl.DateTimeFormat("pt-BR", { dateStyle: "short", timeZone: "UTC" });

export const formatarMoeda = (valor: number) => moeda.format(valor);

export const formatarDataHora = (iso: string) => dataHora.format(new Date(iso));

/** Data sem hora vinda da Api (yyyy-mm-dd). */
export const formatarData = (isoData: string) => data.format(new Date(`${isoData}T00:00:00Z`));

export const formatarDezena = (dezena: number) => dezena.toString().padStart(2, "0");

export const NOMES_DAS_LOTERIAS = { MegaSena: "Mega-Sena", MegaDaVirada: "Mega da Virada" } as const;

/** Valor de <input type="datetime-local"> (horário local do aparelho) para ISO com fuso. */
export function deInputDataHora(valor: string): string {
  return new Date(valor).toISOString();
}

/** Para preencher <input type="datetime-local"> com uma data futura em horário local. */
export function paraInputDataHora(data: Date): string {
  const local = new Date(data.getTime() - data.getTimezoneOffset() * 60_000);
  return local.toISOString().slice(0, 16);
}

/** Lê valores em reais digitados com vírgula ou ponto ("1.234,56", "50", "50.5"). */
export function lerMoeda(texto: string): number | null {
  const limpo = texto.trim().replace(/\s|R\$/g, "");
  if (!limpo) return null;
  const normalizado = limpo.includes(",") ? limpo.replace(/\./g, "").replace(",", ".") : limpo;
  const valor = Number(normalizado);
  return Number.isFinite(valor) ? Math.round(valor * 100) / 100 : null;
}

export function plural(quantidade: number, singular: string, pluralTexto: string) {
  return `${quantidade} ${quantidade === 1 ? singular : pluralTexto}`;
}
