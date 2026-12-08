/** C(n, k) exato com inteiros (BigInt), como no domínio. */
export function combinacoes(n: number, k: number): number {
  if (!Number.isInteger(n) || !Number.isInteger(k) || k < 0 || n < 0) throw new RangeError("n e k devem ser inteiros não negativos.");
  if (k > n) return 0;
  const menor = Math.min(k, n - k);
  let resultado = BigInt(1);
  for (let i = 1; i <= menor; i++) resultado = (resultado * BigInt(n - menor + i)) / BigInt(i);
  return Number(resultado);
}

/** Quantas apostas simples (6 dezenas) um jogo de n dezenas representa. */
export const apostasSimples = (dezenasPorJogo: number) => combinacoes(dezenasPorJogo, 6);

export const MENOR_JOGO = 6;
export const MAIOR_JOGO = 20;
