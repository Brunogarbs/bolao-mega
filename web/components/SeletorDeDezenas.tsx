"use client";

import { useState } from "react";
import { alternarDezena, completarAleatoriamente, lerDezenasDigitadas, TODAS_AS_DEZENAS } from "@/lib/dezenas";
import { formatarDezena } from "@/lib/formatos";
import { Botao } from "./ui";

/** Cartela 01–60 para marcar exatamente `quantidade` dezenas. */
export function SeletorDeDezenas({
  quantidade,
  valor,
  aoMudar,
  desabilitado = false,
}: {
  quantidade: number;
  valor: number[];
  aoMudar: (dezenas: number[]) => void;
  desabilitado?: boolean;
}) {
  const [digitando, setDigitando] = useState(false);
  const [texto, setTexto] = useState("");
  const completo = valor.length === quantidade;

  // Se as dezenas mudaram por fora (cartela, limpar, jogo salvo), o texto acompanha.
  if (lerDezenasDigitadas(texto).slice(0, quantidade).join() !== valor.join()) setTexto(valor.map(formatarDezena).join(" "));

  return (
    <div className="flex flex-col gap-3">
      <div className="flex items-center justify-between text-sm">
        <span className={completo ? "font-semibold text-marca-700 dark:text-marca-200" : "text-suave"}>
          {valor.length} de {quantidade} dezenas
        </span>
        <button type="button" className="text-marca-700 underline-offset-2 hover:underline dark:text-marca-200" onClick={() => setDigitando((d) => !d)}>
          {digitando ? "Usar cartela" : "Digitar números"}
        </button>
      </div>

      {digitando ? (
        <div className="flex gap-2">
          <input
            aria-label="Dezenas separadas por espaço"
            inputMode="numeric"
            placeholder="Ex.: 04 08 15 16 23 42"
            value={texto}
            disabled={desabilitado}
            onChange={(e) => {
              setTexto(e.target.value);
              aoMudar(lerDezenasDigitadas(e.target.value).slice(0, quantidade));
            }}
            className="min-h-11 flex-1 rounded-xl border border-borda bg-superficie px-3 text-base outline-none focus:border-marca-500 focus:ring-2 focus:ring-marca-500/30"
          />
        </div>
      ) : (
        <div role="group" aria-label="Cartela de dezenas" className="grid grid-cols-6 gap-1.5 sm:grid-cols-10">
          {TODAS_AS_DEZENAS.map((d) => {
            const marcada = valor.includes(d);
            const bloqueada = !marcada && completo;
            return (
              <button
                key={d}
                type="button"
                aria-pressed={marcada}
                disabled={desabilitado || bloqueada}
                onClick={() => aoMudar(alternarDezena(valor, d, quantidade))}
                className={`tabular aspect-square rounded-full border text-sm font-semibold transition-colors ${
                  marcada
                    ? "border-marca-600 bg-marca-600 text-white"
                    : "border-borda bg-superficie hover:border-marca-500 disabled:opacity-40 disabled:hover:border-borda"
                }`}
              >
                {formatarDezena(d)}
              </button>
            );
          })}
        </div>
      )}

      <div className="flex gap-2">
        <Botao variante="secundario" className="flex-1" disabled={desabilitado || completo} onClick={() => aoMudar(completarAleatoriamente(valor, quantidade))}>
          Completar aleatório
        </Botao>
        <Botao
          variante="secundario"
          className="flex-1"
          disabled={desabilitado || valor.length === 0}
          onClick={() => {
            setTexto("");
            aoMudar([]);
          }}
        >
          Limpar
        </Botao>
      </div>
    </div>
  );
}
