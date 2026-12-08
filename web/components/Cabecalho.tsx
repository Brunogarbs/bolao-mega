"use client";

import Link from "next/link";
import { sair, useApi } from "@/lib/api";
import type { Usuario } from "@/lib/tipos";

export function Cabecalho() {
  const { data: eu } = useApi<Usuario>("me");
  return (
    <header className="sticky top-0 z-10 border-b border-borda bg-superficie/90 pt-[env(safe-area-inset-top)] backdrop-blur">
      <div className="mx-auto flex h-14 max-w-2xl items-center justify-between gap-3 px-4">
        <Link href="/" className="flex items-center gap-2 font-bold text-marca-700 dark:text-marca-200">
          <span aria-hidden className="inline-flex size-7 items-center justify-center rounded-full bg-marca-600 text-xs text-white">
            BM
          </span>
          Bolão Mega
        </Link>
        <div className="flex items-center gap-1 text-sm">
          <Link href="/meus-jogos" className="rounded-lg px-2 py-1.5 hover:bg-fundo">
            Meus jogos
          </Link>
          <button type="button" onClick={sair} className="rounded-lg px-2 py-1.5 text-suave hover:bg-fundo" title={eu ? `Sair (${eu.usuario})` : "Sair"}>
            Sair
          </button>
        </div>
      </div>
    </header>
  );
}

export function Voltar({ href, children }: { href: string; children: React.ReactNode }) {
  return (
    <Link href={href} className="mb-2 inline-flex items-center gap-1 text-sm text-suave hover:text-texto">
      <span aria-hidden>←</span> {children}
    </Link>
  );
}
