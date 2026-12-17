"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";
import { useEffect, useRef } from "react";
import { sair, useApi } from "@/lib/api";
import type { PedidoParaAprovar, Usuario } from "@/lib/tipos";
import { plural } from "@/lib/formatos";
import { AlternarTema } from "./AlternarTema";
import { Marca } from "./Marca";
import { ANCORA_DOS_PEDIDOS } from "./PedidosParaAprovar";

export function Cabecalho() {
  const { data: eu } = useApi<Usuario>("me");
  const { data: pedidos } = useApi<PedidoParaAprovar[]>("join-requests");
  const caminho = usePathname();

  return (
    <header className="sticky top-0 z-20 border-b border-borda bg-fundo/80 pt-[env(safe-area-inset-top)] backdrop-blur-md">
      <div className="mx-auto flex h-15 max-w-2xl items-center justify-between gap-1 px-4">
        <Marca />
        {/* A margem compensa a área de toque da conta, maior que a bola. */}
        <nav className="-mr-1.5 flex items-center text-sm">
          <Link
            href="/meus-jogos"
            aria-current={caminho === "/meus-jogos" ? "page" : undefined}
            className="flex min-h-11 items-center px-2 font-semibold text-suave transition-colors hover:text-texto aria-[current=page]:text-texto"
          >
            {/* Com o sininho não cabe tudo em tela estreita. */}
            <span className={pedidos?.length ? "max-sm:hidden" : ""}>Meus jogos</span>
            {!!pedidos?.length && <span className="sm:hidden">Jogos</span>}
          </Link>
          {!!pedidos?.length && (
            <Link
              href={`/#${ANCORA_DOS_PEDIDOS}`}
              // Quem já está no endereço da âncora não navega de novo, então rola por aqui.
              onClick={() => document.getElementById(ANCORA_DOS_PEDIDOS)?.scrollIntoView()}
              aria-label={plural(pedidos.length, "pedido para entrar esperando você", "pedidos para entrar esperando você")}
              title="Pedidos para entrar"
              className="relative flex size-11 items-center justify-center rounded-full text-suave hover:text-texto"
            >
              <svg aria-hidden viewBox="0 0 24 24" className="size-5" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
                <path d="M6 8a6 6 0 1 1 12 0c0 7 3 8 3 8H3s3-1 3-8M10 20a2 2 0 0 0 4 0" />
              </svg>
              <span className="tabular absolute top-1 right-0.5 flex h-4.5 min-w-4.5 items-center justify-center rounded-full bg-red-600 px-1 text-xs font-bold text-white">
                {pedidos.length}
              </span>
            </Link>
          )}
          <AlternarTema />
          <MenuDaConta eu={eu} caminho={caminho} />
        </nav>
      </div>
    </header>
  );
}

function MenuDaConta({ eu, caminho }: { eu?: Usuario; caminho: string }) {
  const menu = useRef<HTMLDetailsElement>(null);

  // Trocou de página: fecha, senão o menu cobre a tela nova.
  useEffect(() => {
    if (menu.current) menu.current.open = false;
  }, [caminho]);

  useEffect(() => {
    function tocarFora(e: PointerEvent) {
      if (menu.current?.open && !menu.current.contains(e.target as Node)) menu.current.open = false;
    }
    function apertarEsc(e: KeyboardEvent) {
      if (e.key !== "Escape" || !menu.current?.open) return;
      menu.current.open = false;
      menu.current.querySelector("summary")?.focus();
    }
    document.addEventListener("pointerdown", tocarFora);
    document.addEventListener("keydown", apertarEsc);
    return () => {
      document.removeEventListener("pointerdown", tocarFora);
      document.removeEventListener("keydown", apertarEsc);
    };
  }, []);

  const fechar = () => {
    if (menu.current) menu.current.open = false;
  };
  const item = "flex min-h-11 w-full items-center rounded-xl px-3 text-left text-sm font-semibold transition-colors";
  return (
    <details ref={menu} className="group relative">
      <summary
        aria-label="Conta"
        className="flex size-11 cursor-pointer list-none items-center justify-center rounded-full transition-transform hover:scale-105 [&::-webkit-details-marker]:hidden"
      >
        <span className="bola bola-ouro size-8 text-sm">{eu?.nome.trim().charAt(0).toUpperCase() ?? "·"}</span>
      </summary>
      <div className="surgir absolute right-0 mt-2 w-56 rounded-2xl border border-borda bg-superficie p-2 shadow-xl shadow-black/10">
        {eu && (
          <div className="px-3 py-2">
            <p className="truncate font-semibold">{eu.nome}</p>
            <p className="truncate text-xs text-suave">@{eu.usuario}</p>
          </div>
        )}
        {/* O clique também fecha para quem já está em Minha conta. */}
        <Link href="/conta" onClick={fechar} className={`${item} hover:bg-superficie-2`}>
          Minha conta
        </Link>
        <Link href="/ajuda" onClick={fechar} className={`${item} hover:bg-superficie-2`}>
          Como funciona
        </Link>
        <button type="button" onClick={sair} className={`${item} text-red-700 hover:bg-red-50 dark:text-red-300 dark:hover:bg-red-950/40`}>
          Sair
        </button>
      </div>
    </details>
  );
}

export function Voltar({ href, children }: { href: string; children: React.ReactNode }) {
  return (
    <Link href={href} className="group -mt-3 -mb-1 inline-flex min-h-11 items-center gap-1 text-sm font-medium text-suave transition-colors hover:text-texto">
      <span aria-hidden className="transition-transform group-hover:-translate-x-1">
        ←
      </span>
      {children}
    </Link>
  );
}
