"use client";

import { useEffect, useRef, useState, type ReactNode } from "react";
import { alternarDezena, completarAleatoriamente, lerDezenasDigitadas, TODAS_AS_DEZENAS } from "@/lib/dezenas";
import { formatarDezena } from "@/lib/formatos";
import { Botao } from "./ui";

const GIROS_DA_SURPRESINHA = 9;
const INTERVALO_DO_GIRO = 65;

/**
 * Volante 01–60 para marcar exatamente `quantidade` dezenas. O contador e os botões ficam numa barra que gruda embaixo,
 * para não precisar rolar até o fim: `acao` é o botão principal e `aviso`, o resultado dele.
 */
export function SeletorDeDezenas({
  quantidade,
  valor,
  aoMudar,
  desabilitado = false,
  surpresinha: temSurpresinha = true,
  acao,
  aviso,
  children,
}: {
  quantidade: number;
  valor: number[];
  aoMudar: (dezenas: number[]) => void;
  desabilitado?: boolean;
  surpresinha?: boolean;
  acao: ReactNode;
  aviso?: ReactNode;
  /** Outros campos, entre o volante e a barra. */
  children?: ReactNode;
}) {
  const [digitando, setDigitando] = useState(false);
  const [texto, setTexto] = useState("");
  // Muda a cada "completar aleatório" para as bolas novas estalarem de novo.
  const [rodada, setRodada] = useState(0);
  // Bolas que piscam enquanto a surpresinha "gira" (só enfeite; o sorteio que vale é um só, no fim).
  const [piscando, setPiscando] = useState<number[]>([]);
  const giro = useRef<ReturnType<typeof setInterval>>(undefined);
  useEffect(() => () => clearInterval(giro.current), []);
  const girando = piscando.length > 0;
  const completo = valor.length === quantidade;

  function surpresinha() {
    const sortear = () => {
      setPiscando([]);
      setRodada((r) => r + 1);
      aoMudar(completarAleatoriamente(valor, quantidade));
    };
    if (digitando || window.matchMedia("(prefers-reduced-motion: reduce)").matches) return sortear();
    let voltas = 0;
    const girar = () => setPiscando(completarAleatoriamente(valor, quantidade).filter((d) => !valor.includes(d)));
    girar();
    giro.current = setInterval(() => {
      if (++voltas < GIROS_DA_SURPRESINHA) return girar();
      clearInterval(giro.current);
      sortear();
    }, INTERVALO_DO_GIRO);
  }

  // Se as dezenas mudaram por fora (volante, limpar, jogo salvo), o texto acompanha.
  if (lerDezenasDigitadas(texto).slice(0, quantidade).join() !== valor.join()) setTexto(valor.map(formatarDezena).join(" "));

  const progresso = Math.round((valor.length / quantidade) * 100);

  return (
    <div className="flex flex-col gap-3">
      <div className="-my-3 flex items-center justify-between gap-3 text-sm font-semibold">
        <button type="button" className="min-h-11 pr-3 text-suave disabled:opacity-50" disabled={desabilitado || valor.length === 0 || girando} onClick={() => aoMudar([])}>
          Limpar
        </button>
        <button type="button" className="min-h-11 pl-3 text-marca-700 dark:text-marca-300" onClick={() => setDigitando((d) => !d)}>
          {digitando ? "Usar volante" : "Digitar números"}
        </button>
      </div>

      {digitando ? (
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
          className="surgir min-h-12 rounded-xl border border-contorno bg-superficie px-3 font-display text-lg tracking-widest outline-none focus:border-marca-500 focus:shadow-[0_0_0_4px_rgb(31_157_91/0.15)]"
        />
      ) : (
        <div role="group" aria-label="Volante de dezenas" className="grid grid-cols-6 gap-1 rounded-2xl bg-superficie-2 p-1 min-[380px]:gap-1.5 min-[380px]:p-2 sm:grid-cols-10">
          {TODAS_AS_DEZENAS.map((d) => {
            const marcada = valor.includes(d);
            const bloqueada = !marcada && completo;
            return (
              <button
                key={marcada ? `${d}-${rodada}` : d}
                type="button"
                aria-pressed={marcada}
                aria-label={`Dezena ${formatarDezena(d)}`}
                disabled={desabilitado || bloqueada || girando}
                onClick={() => aoMudar(alternarDezena(valor, d, quantidade))}
                className={`bola bola-interativa tabular aspect-square text-sm disabled:cursor-not-allowed disabled:opacity-35 ${
                  marcada ? "bola-verde estalo" : piscando.includes(d) ? "bola-ouro opacity-100!" : "bola-apagada hover:text-texto"
                }`}
              >
                {formatarDezena(d)}
              </button>
            );
          })}
        </div>
      )}

      {children}

      <div className="sticky bottom-(--rodape) z-10 -mx-4 flex flex-col gap-2.5 bg-superficie px-4 pb-3">
        <div className="-mx-4 h-1 bg-superficie-2" aria-hidden>
          <div
            className={`h-full transition-[width] duration-300 ease-[var(--ease-mola)] ${completo ? "bg-marca-500" : "bg-ouro-400"}`}
            style={{ width: `${progresso}%` }}
          />
        </div>
        {aviso}
        <div className="flex items-center gap-2">
          <span role="status" className={`tabular shrink-0 text-sm font-semibold ${completo ? "text-marca-700 dark:text-marca-300" : "text-suave"}`}>
            {valor.length}/{quantidade}
            <span className="sr-only"> dezenas marcadas</span>
          </span>
          {temSurpresinha && (
            <Botao variante="secundario" className="group px-3" disabled={desabilitado || completo || girando} onClick={surpresinha}>
              <svg viewBox="0 0 24 24" aria-hidden className="size-4 max-[400px]:hidden transition-transform duration-500 group-hover:rotate-180" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
                <rect x="3" y="3" width="18" height="18" rx="4" />
                <circle cx="8.5" cy="8.5" r="1" fill="currentColor" />
                <circle cx="15.5" cy="15.5" r="1" fill="currentColor" />
                <circle cx="12" cy="12" r="1" fill="currentColor" />
              </svg>
              Surpresinha
            </Botao>
          )}
          {acao}
        </div>
      </div>
    </div>
  );
}
