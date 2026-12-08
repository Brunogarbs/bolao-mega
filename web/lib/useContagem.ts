"use client";

import { useEffect, useRef, useState } from "react";

/** Anima um número de onde estava até `alvo` (contador). Sem animação se o usuário pediu menos movimento. */
export function useContagem(alvo: number, duracao = 700): number {
  const [valor, setValor] = useState(alvo);
  const anterior = useRef(0);

  useEffect(() => {
    const inicio = anterior.current;
    anterior.current = alvo;
    if (inicio === alvo || window.matchMedia("(prefers-reduced-motion: reduce)").matches) {
      const quadro = requestAnimationFrame(() => setValor(alvo));
      return () => cancelAnimationFrame(quadro);
    }
    const comeco = performance.now();
    let quadro = 0;
    const passo = (agora: number) => {
      const t = Math.min(1, (agora - comeco) / duracao);
      const suave = 1 - Math.pow(1 - t, 3);
      setValor(inicio + (alvo - inicio) * suave);
      if (t < 1) quadro = requestAnimationFrame(passo);
    };
    quadro = requestAnimationFrame(passo);
    return () => cancelAnimationFrame(quadro);
  }, [alvo, duracao]);

  return valor;
}
