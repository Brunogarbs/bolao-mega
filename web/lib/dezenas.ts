// Regras de seleção de dezenas no front (a validação definitiva é da Api).

export const MENOR_DEZENA = 1;
export const MAIOR_DEZENA = 60;
export const TODAS_AS_DEZENAS = Array.from({ length: MAIOR_DEZENA }, (_, i) => i + 1);

/** Marca ou desmarca uma dezena, sem passar do limite. Devolve sempre em ordem crescente. */
export function alternarDezena(selecionadas: number[], dezena: number, limite: number): number[] {
  if (selecionadas.includes(dezena)) return selecionadas.filter((d) => d !== dezena);
  if (selecionadas.length >= limite) return selecionadas;
  return [...selecionadas, dezena].sort((a, b) => a - b);
}

/** Completa a seleção com dezenas aleatórias até o limite ("surpresinha"). */
export function completarAleatoriamente(selecionadas: number[], limite: number, aleatorio: () => number = Math.random): number[] {
  const disponiveis = TODAS_AS_DEZENAS.filter((d) => !selecionadas.includes(d));
  const resultado = [...selecionadas];
  while (resultado.length < limite && disponiveis.length > 0) {
    const indice = Math.floor(aleatorio() * disponiveis.length);
    resultado.push(disponiveis.splice(indice, 1)[0]);
  }
  return resultado.sort((a, b) => a - b);
}

/** Lê dezenas digitadas ("4 8 15-16, 23 42") — atalho para quem já tem o jogo anotado. */
export function lerDezenasDigitadas(texto: string): number[] {
  const numeros = texto.match(/\d+/g)?.map(Number) ?? [];
  return [...new Set(numeros.filter((n) => n >= MENOR_DEZENA && n <= MAIOR_DEZENA))].sort((a, b) => a - b);
}
