"use client";

import { useEffect, useState, type CSSProperties, type PointerEvent, type ReactNode } from "react";
import { tempoRestante } from "@/lib/formatos";

/** Inclina o conteúdo em 3D seguindo o mouse (no toque, não faz nada). O brilho é do `.brilho-do-mouse`. */
export function Inclinavel({ children, className = "" }: { children: ReactNode; className?: string }) {
  function mover(e: PointerEvent<HTMLDivElement>) {
    if (e.pointerType !== "mouse") return;
    const alvo = e.currentTarget;
    const { left, top, width, height } = alvo.getBoundingClientRect();
    const x = (e.clientX - left) / width;
    const y = (e.clientY - top) / height;
    alvo.style.setProperty("--rx", `${(0.5 - y) * 7}deg`);
    alvo.style.setProperty("--ry", `${(x - 0.5) * 7}deg`);
    alvo.style.setProperty("--mx", `${x * 100}%`);
    alvo.style.setProperty("--my", `${y * 100}%`);
  }
  function soltar(e: PointerEvent<HTMLDivElement>) {
    e.currentTarget.style.setProperty("--rx", "0deg");
    e.currentTarget.style.setProperty("--ry", "0deg");
  }
  return (
    <div className={`inclinavel ${className}`} onPointerMove={mover} onPointerLeave={soltar}>
      {children}
    </div>
  );
}

const PECAS = Array.from({ length: 36 }, (_, i) => i);
const CORES_DAS_PECAS = ["bola-verde", "bola-ouro", "", "papel-verde", "papel-ouro"];

/** Chuva de bolinhas e papel picado, uma vez, por cima da tela. Só enfeite. */
export function Chuva() {
  const [visivel, setVisivel] = useState(true);
  useEffect(() => {
    const fim = setTimeout(() => setVisivel(false), 4500);
    return () => clearTimeout(fim);
  }, []);
  if (!visivel) return null;
  return (
    <div aria-hidden className="chuva pointer-events-none fixed inset-0 z-50 overflow-hidden">
      {PECAS.map((i) => {
        const cor = CORES_DAS_PECAS[i % CORES_DAS_PECAS.length];
        const papel = cor.startsWith("papel");
        // Espalha sem sortear: multiplicar por um número primo dá uma distribuição irregular e estável.
        const estilo = {
          left: `${(i * 37) % 100}%`,
          "--desvio": `${((i * 53) % 140) - 70}px`,
          "--giro": `${((i * 97) % 900) - 450}deg`,
          animationDelay: `${(i * 71) % 900}ms`,
          animationDuration: `${2200 + ((i * 131) % 1300)}ms`,
        } as CSSProperties;
        // A bola fica dentro da peça porque `.bola` é position: relative.
        return (
          <span key={i} style={estilo} className={`peca ${papel ? cor : ""}`}>
            {!papel && <span className={`bola ${cor} size-5`} />}
          </span>
        );
      })}
    </div>
  );
}

/** Carimbo inclinado que "bate" ao aparecer. */
export function Carimbo({ children, tom = "verde" }: { children: ReactNode; tom?: "verde" | "vermelho" }) {
  return <span className={`carimbo ${tom === "vermelho" ? "carimbo-vermelho" : ""}`}>{children}</span>;
}

/** Contagem regressiva até um prazo; some quando acaba. */
export function ContagemRegressiva({ ate, rotulo }: { ate: string; rotulo: string }) {
  const [agora, setAgora] = useState(() => Date.now());
  useEffect(() => {
    const relogio = setInterval(() => setAgora(Date.now()), 1000);
    return () => clearInterval(relogio);
  }, []);

  const resta = tempoRestante(ate, agora);
  if (!resta) return null;
  const partes = [
    { nome: "dias", valor: resta.dias },
    { nome: "horas", valor: resta.horas },
    { nome: "min", valor: resta.minutos },
    { nome: "seg", valor: resta.segundos },
  ];
  const urgente = resta.dias === 0;
  return (
    <div className="surgir flex items-center justify-between gap-3 rounded-2xl border border-borda bg-superficie px-4 py-3">
      <p className="text-sm font-semibold">{rotulo}</p>
      <div role="timer" aria-label={`${resta.dias} dias, ${resta.horas} horas e ${resta.minutos} minutos`} className="flex gap-1.5">
        {partes.map((p) => (
          <div key={p.nome} aria-hidden className="text-center">
            <span className={`placar tabular ${urgente ? "placar-urgente" : ""}`}>
              {/* A chave muda junto com o número: o dígito novo entra girando. */}
              <span key={p.valor} className="virar">
                {p.valor.toString().padStart(2, "0")}
              </span>
            </span>
            <span className="mt-0.5 block text-[10px] font-semibold text-suave">{p.nome}</span>
          </div>
        ))}
      </div>
    </div>
  );
}
