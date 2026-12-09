"use client";

/** A partir daqui o servidor provavelmente estava dormindo (hospedagem gratuita) e vale explicar a demora. */
export const DEMORA = 4_000;

let demorando = 0;
const ouvintes = new Set<() => void>();

function mudar(quanto: number) {
  demorando += quanto;
  ouvintes.forEach((avisar) => avisar());
}

/** Acompanha uma chamada ao servidor: se passar de DEMORA, o aviso aparece até ela terminar. */
export async function comEspera<T>(chamada: Promise<T>): Promise<T> {
  let contada = false;
  const relogio = setTimeout(() => {
    contada = true;
    mudar(1);
  }, DEMORA);
  try {
    return await chamada;
  } finally {
    clearTimeout(relogio);
    if (contada) mudar(-1);
  }
}

export const estaDemorando = () => demorando > 0;

export function ouvirDemora(avisar: () => void) {
  ouvintes.add(avisar);
  return () => void ouvintes.delete(avisar);
}
