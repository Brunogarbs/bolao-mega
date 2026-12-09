// Formatação para exibição (pt-BR, horário de Brasília).

const moeda = new Intl.NumberFormat("pt-BR", { style: "currency", currency: "BRL" });
const dataHora = new Intl.DateTimeFormat("pt-BR", { dateStyle: "short", timeStyle: "short", timeZone: "America/Sao_Paulo" });
const data = new Intl.DateTimeFormat("pt-BR", { dateStyle: "short", timeZone: "UTC" });

export const formatarMoeda = (valor: number) => moeda.format(valor);

export const formatarDataHora = (iso: string) => dataHora.format(new Date(iso));

/** Data sem hora vinda da Api (yyyy-mm-dd). */
export const formatarData = (isoData: string) => data.format(new Date(`${isoData}T00:00:00Z`));

export const formatarDezena = (dezena: number) => dezena.toString().padStart(2, "0");

/** Código do bolão em dois blocos, mais fácil de ditar. A busca aceita com ou sem o hífen. */
export const formatarCodigo = (codigo: string) => `${codigo.slice(0, 4)}-${codigo.slice(4)}`;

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

export function plural(quantidade: number, singular: string, pluralTexto: string) {
  return `${quantidade} ${quantidade === 1 ? singular : pluralTexto}`;
}

/** 12 dígitos contando os centavos: o limite da coluna no banco, numeric(12,2). */
const MAXIMO_DE_DIGITOS = 12;

/**
 * Máscara de reais: lê só os dígitos do texto, com os dois últimos como centavos. `anterior` é o valor antes
 * da tecla: apagar sobre "R$ 0,00" esvazia o campo (senão ele ficaria preso no zero).
 */
export function digitarMoeda(texto: string, anterior: number | null): number | null {
  const digitos = texto.replace(/\D/g, "");
  if (!digitos || (anterior === 0 && digitos.length < 3)) return null;
  const centavos = digitos.replace(/^0+/, "").slice(0, MAXIMO_DE_DIGITOS);
  return Number(centavos || "0") / 100;
}

/** Tempo até um prazo, ou null se já passou. */
export function tempoRestante(ate: string, agora: number) {
  const total = Math.floor((new Date(ate).getTime() - agora) / 1000);
  if (total <= 0) return null;
  return {
    dias: Math.floor(total / 86_400),
    horas: Math.floor(total / 3_600) % 24,
    minutos: Math.floor(total / 60) % 60,
    segundos: total % 60,
  };
}
