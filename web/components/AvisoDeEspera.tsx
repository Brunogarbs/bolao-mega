"use client";

import { useEffect, useSyncExternalStore } from "react";
import { comEspera, estaDemorando, ouvirDemora } from "@/lib/espera";

/** Explica a demora quando o servidor precisa acordar. */
export function AvisoDeEspera() {
  const demorando = useSyncExternalStore(ouvirDemora, estaDemorando, () => false);
  return (
    <div role="status" className="pointer-events-none fixed inset-x-0 bottom-[calc(1rem+env(safe-area-inset-bottom))] z-50 flex justify-center px-4">
      {demorando && (
        <div className="surgir flex max-w-sm items-center gap-3 rounded-2xl border border-borda bg-superficie px-4 py-3 text-sm shadow-xl shadow-black/15">
          <span aria-hidden className="bola bola-ouro size-8 shrink-0 animate-bounce text-xs motion-reduce:animate-none">
            60
          </span>
          <p>
            <strong className="font-semibold">Acordando o servidor…</strong>{" "}
            <span className="text-suave">Quando ninguém usa por um tempo, ele dorme. Pode levar até 1 minuto.</span>
          </p>
        </div>
      )}
    </div>
  );
}

/** Nas telas de entrada, já vai acordando o servidor enquanto a pessoa digita. */
export function AcordarServidor() {
  useEffect(() => {
    comEspera(fetch("/api/health/live")).catch(() => {});
  }, []);
  return null;
}
