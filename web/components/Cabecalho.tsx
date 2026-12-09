"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";
import { sair, useApi } from "@/lib/api";
import type { PedidoParaAprovar, Usuario } from "@/lib/tipos";
import { plural } from "@/lib/formatos";
import { AlternarTema } from "./AlternarTema";
import { Marca } from "./Marca";

export function Cabecalho() {
  const { data: eu } = useApi<Usuario>("me");
  const { data: pedidos } = useApi<PedidoParaAprovar[]>("join-requests");
  const caminho = usePathname();
  const inicial = eu?.nome.trim().charAt(0).toUpperCase();

  return (
    <header className="sticky top-0 z-20 border-b border-borda bg-fundo/80 pt-[env(safe-area-inset-top)] backdrop-blur-md">
      <div className="mx-auto flex h-15 max-w-2xl items-center justify-between gap-3 px-4">
        <Marca />
        <nav className="flex items-center gap-1 text-sm">
          <Link
            href="/meus-jogos"
            aria-current={caminho === "/meus-jogos" ? "page" : undefined}
            className="link-animado mx-2 py-1 font-semibold text-suave transition-colors hover:text-texto aria-[current=page]:text-texto"
          >
            {/* Com o sininho não cabe tudo em tela estreita. */}
            <span className={pedidos?.length ? "max-sm:hidden" : ""}>Meus jogos</span>
            {!!pedidos?.length && <span className="sm:hidden">Jogos</span>}
          </Link>
          {!!pedidos?.length && (
            <Link
              href="/"
              aria-label={plural(pedidos.length, "pedido para entrar esperando você", "pedidos para entrar esperando você")}
              title="Pedidos para entrar"
              className="relative flex size-10 items-center justify-center rounded-full text-suave hover:text-texto"
            >
              <svg aria-hidden viewBox="0 0 24 24" className="size-5" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
                <path d="M6 8a6 6 0 1 1 12 0c0 7 3 8 3 8H3s3-1 3-8M10 20a2 2 0 0 0 4 0" />
              </svg>
              <span className="tabular absolute top-0.5 right-0 flex h-4.5 min-w-4.5 items-center justify-center rounded-full bg-red-600 px-1 text-[11px] font-bold text-white">
                {pedidos.length}
              </span>
            </Link>
          )}
          <AlternarTema />
          <details className="group relative">
            <summary
              aria-label="Conta"
              className="flex size-10 cursor-pointer list-none items-center justify-center rounded-full transition-transform hover:scale-105 [&::-webkit-details-marker]:hidden"
            >
              <span className="bola bola-ouro size-8 text-sm">{inicial ?? "·"}</span>
            </summary>
            <div className="surgir absolute right-0 mt-2 w-56 rounded-2xl border border-borda bg-superficie p-2 shadow-xl shadow-black/10">
              {eu && (
                <div className="px-3 py-2">
                  <p className="truncate font-semibold">{eu.nome}</p>
                  <p className="truncate text-xs text-suave">@{eu.usuario}</p>
                </div>
              )}
              <Link href="/conta" className="block rounded-xl px-3 py-2 text-sm font-semibold transition-colors hover:bg-superficie-2">
                Minha conta
              </Link>
              <button
                type="button"
                onClick={sair}
                className="w-full rounded-xl px-3 py-2 text-left text-sm font-semibold text-red-700 transition-colors hover:bg-red-50 dark:text-red-300 dark:hover:bg-red-950/40"
              >
                Sair
              </button>
            </div>
          </details>
        </nav>
      </div>
    </header>
  );
}

export function Voltar({ href, children }: { href: string; children: React.ReactNode }) {
  return (
    <Link href={href} className="group mb-2 inline-flex items-center gap-1 text-sm font-medium text-suave transition-colors hover:text-texto">
      <span aria-hidden className="transition-transform group-hover:-translate-x-1">
        ←
      </span>
      {children}
    </Link>
  );
}
