"use client";

import { useSyncExternalStore } from "react";
import { CHAVE_DO_TEMA, COR_DA_BARRA } from "@/lib/tema";

const EVENTO = "bolao-tema";

function assinar(aoMudar: () => void) {
  window.addEventListener(EVENTO, aoMudar);
  return () => window.removeEventListener(EVENTO, aoMudar);
}

const estaEscuro = () => document.documentElement.classList.contains("dark");

function aplicar(escuro: boolean) {
  document.documentElement.classList.toggle("dark", escuro);
  document.querySelector('meta[name="theme-color"]')?.setAttribute("content", escuro ? COR_DA_BARRA.escuro : COR_DA_BARRA.claro);
  try {
    localStorage.setItem(CHAVE_DO_TEMA, escuro ? "escuro" : "claro");
  } catch {
    // Navegação privada: o tema só vale nesta visita.
  }
  window.dispatchEvent(new Event(EVENTO));
}

export function AlternarTema({ className = "relative" }: { className?: string }) {
  const escuro = useSyncExternalStore(assinar, estaEscuro, () => false);

  function alternar(e: React.MouseEvent<HTMLButtonElement>) {
    const proximo = !escuro;
    const semAnimacao = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    if (!document.startViewTransition || semAnimacao) return aplicar(proximo);

    // O novo tema se abre num círculo a partir do botão.
    const { left, top, width, height } = e.currentTarget.getBoundingClientRect();
    const x = left + width / 2;
    const y = top + height / 2;
    const raiz = document.documentElement.style;
    raiz.setProperty("--tema-x", `${x}px`);
    raiz.setProperty("--tema-y", `${y}px`);
    raiz.setProperty("--tema-raio", `${Math.hypot(Math.max(x, innerWidth - x), Math.max(y, innerHeight - y))}px`);
    document.startViewTransition(() => aplicar(proximo));
  }

  return (
    <button
      type="button"
      onClick={alternar}
      aria-label={escuro ? "Usar tema claro" : "Usar tema escuro"}
      title={escuro ? "Tema claro" : "Tema escuro"}
      className={`group inline-flex size-10 items-center justify-center overflow-hidden rounded-full text-suave transition-colors hover:bg-superficie-2 hover:text-texto ${className}`}
    >
      {/* Os ícones seguem a classe .dark (CSS), sem esperar a hidratação. */}
      {/* Sol */}
      <svg
        viewBox="0 0 24 24"
        aria-hidden
        className="absolute size-5 transition-all duration-500 ease-[var(--ease-mola)] group-hover:rotate-45 dark:translate-y-6 dark:rotate-90 dark:opacity-0"
        fill="none"
        stroke="currentColor"
        strokeWidth="2"
        strokeLinecap="round"
      >
        <circle cx="12" cy="12" r="4" />
        <path d="M12 2v2M12 20v2M4.9 4.9l1.4 1.4M17.7 17.7l1.4 1.4M2 12h2M20 12h2M4.9 19.1l1.4-1.4M17.7 6.3l1.4-1.4" />
      </svg>
      {/* Lua */}
      <svg
        viewBox="0 0 24 24"
        aria-hidden
        className="absolute size-5 -translate-y-6 -rotate-90 opacity-0 transition-all duration-500 ease-[var(--ease-mola)] dark:translate-y-0 dark:rotate-0 dark:opacity-100 dark:group-hover:-rotate-12"
        fill="none"
        stroke="currentColor"
        strokeWidth="2"
        strokeLinecap="round"
        strokeLinejoin="round"
      >
        <path d="M20.5 14.5A8.5 8.5 0 0 1 9.5 3.5a8.5 8.5 0 1 0 11 11Z" />
      </svg>
    </button>
  );
}
