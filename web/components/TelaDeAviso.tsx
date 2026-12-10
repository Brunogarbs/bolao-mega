import type { ReactNode } from "react";
import { Marca } from "./Marca";

/** Tela inteira para quando não há página: endereço errado ou falha inesperada. */
export function TelaDeAviso({ titulo, texto, children }: { titulo: string; texto: string; children: ReactNode }) {
  return (
    <main className="mx-auto flex w-full max-w-sm flex-1 flex-col items-center justify-center gap-6 px-4 py-12 text-center">
      <Marca />
      <div>
        <h1 className="text-2xl font-extrabold">{titulo}</h1>
        <p className="mt-2 text-suave">{texto}</p>
      </div>
      <div className="flex w-full flex-col gap-3">{children}</div>
    </main>
  );
}
