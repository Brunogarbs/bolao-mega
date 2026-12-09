"use client";

import { useCallback, useEffect, useRef, useState } from "react";
import { api } from "./api";
import type { BuscaDoResultado } from "./tipos";

export type EstadoDaBusca = "buscando" | BuscaDoResultado["situacao"];

/**
 * Procura o resultado oficial ao abrir a conferência, para ninguém precisar digitar. Falha não atrapalha a tela: o
 * organizador ainda pode informar. A Api guarda a resposta da Caixa por alguns minutos.
 */
export function useResultadoOficial(bolaoId: string, concurso: number | undefined, procurar: boolean, aoEncontrar: () => Promise<unknown>) {
  const [busca, setBusca] = useState<{ concurso?: number; estado: EstadoDaBusca }>({ estado: "buscando" });
  const encontrou = useRef(aoEncontrar);
  useEffect(() => {
    encontrou.current = aoEncontrar;
  });

  const consultar = useCallback(async (): Promise<EstadoDaBusca> => {
    try {
      const { situacao } = await api<BuscaDoResultado>(`pools/${bolaoId}/result/official`, "POST");
      if (situacao === "Encontrado") await encontrou.current();
      return situacao;
    } catch {
      return "Falhou";
    }
  }, [bolaoId]);

  useEffect(() => {
    if (procurar && concurso) consultar().then((estado) => setBusca({ concurso, estado }));
  }, [procurar, concurso, consultar]);

  const buscar = () => {
    setBusca({ concurso, estado: "buscando" });
    consultar().then((estado) => setBusca({ concurso, estado }));
  };
  // Resposta de antes de trocarem o concurso do bolão não vale.
  const estado = busca.concurso === concurso ? busca.estado : "buscando";
  return { estado, buscar };
}
