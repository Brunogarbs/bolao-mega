"use client";

import Link from "next/link";
import { useParams, usePathname } from "next/navigation";
import { useApi } from "@/lib/api";
import { formatarMoeda, NOMES_DAS_LOTERIAS } from "@/lib/formatos";
import type { Bolao } from "@/lib/tipos";
import { Voltar } from "./Cabecalho";
import { Etiqueta } from "./ui";

const ABAS = [
  { caminho: "", nome: "Resumo", icone: "M4 5h16v4a3 3 0 0 0 0 6v4H4v-4a3 3 0 0 0 0-6zM14 5v14" },
  { caminho: "/jogos", nome: "Jogos", icone: "M4 4h6v6H4zM14 4h6v6h-6zM4 14h6v6H4zM14 17h6M17 14v6" },
  { caminho: "/conferencia", nome: "Conferência", icone: "M12 3a9 9 0 1 0 0 18 9 9 0 0 0 0-18M8 12l3 3 5-6" },
  { caminho: "/rateio", nome: "Rateio", icone: "M12 3a9 9 0 1 0 9 9h-9zM16 3.5A9 9 0 0 1 20.5 8H16z" },
];

export function CabecalhoDoBolao() {
  const { id } = useParams<{ id: string }>();
  const caminhoAtual = usePathname();
  const { data: bolao } = useApi<Bolao>(`pools/${id}`);
  const ativa = ABAS.findIndex((aba) => caminhoAtual === `/boloes/${id}${aba.caminho}`);

  return (
    <div className="mb-4">
      <Voltar href="/">Meus bolões</Voltar>
      <div className="flex items-start justify-between gap-3">
        <div className="min-w-0">
          {bolao ? (
            <>
              <p className="text-xs font-bold tracking-widest text-marca-700 uppercase dark:text-marca-300">
                {NOMES_DAS_LOTERIAS[bolao.loteria]} · concurso {bolao.concurso}
              </p>
              <h1 className="line-clamp-2 text-2xl leading-tight font-extrabold break-words">{bolao.nome}</h1>
              <p className="text-sm text-suave">
                {bolao.dezenasPorJogo} dezenas por jogo · {formatarMoeda(bolao.valorPorPessoa)} por pessoa
              </p>
            </>
          ) : (
            <div className="flex flex-col gap-2 py-1">
              <div className="esqueleto h-3 w-32 rounded" />
              <div className="esqueleto h-7 w-48 rounded-lg" />
            </div>
          )}
        </div>
        {bolao && <Etiqueta tom={bolao.aceitaJogos ? "verde" : "neutro"}>{bolao.aceitaJogos ? "Aberto" : "Encerrado"}</Etiqueta>}
      </div>
      <nav aria-label="Seções do bolão" className="relative mt-4 hidden grid-cols-4 sm:grid rounded-2xl border border-borda bg-superficie-2 p-1">
        {/* Indicador que desliza até a aba ativa. */}
        <span
          aria-hidden
          hidden={ativa < 0}
          className="absolute inset-y-1 left-1 w-[calc((100%-0.5rem)/4)] rounded-xl bg-superficie shadow-[0_1px_0_var(--borda),0_4px_12px_-4px_rgb(var(--sombra)/0.25)] transition-transform duration-400 ease-[var(--ease-mola)]"
          style={{ transform: `translateX(${Math.max(0, ativa) * 100}%)` }}
        />
        {ABAS.map((aba, i) => (
          <Link
            key={aba.nome}
            href={`/boloes/${id}${aba.caminho}`}
            aria-current={i === ativa ? "page" : undefined}
            className="relative z-10 flex min-h-11 items-center justify-center rounded-xl text-sm font-semibold text-suave transition-colors hover:text-texto aria-[current=page]:text-texto"
          >
            {aba.nome}
          </Link>
        ))}
      </nav>
      {/* No celular, as mesmas seções ficam ao alcance do polegar. A classe avisa o CSS da altura (--rodape). */}
      <nav
        aria-label="Seções do bolão"
        className="navegacao-de-baixo fixed inset-x-0 bottom-0 z-20 grid h-(--rodape) grid-cols-4 border-t border-borda bg-superficie pb-[env(safe-area-inset-bottom)] sm:hidden"
      >
        {ABAS.map((aba, i) => (
          <Link
            key={aba.nome}
            href={`/boloes/${id}${aba.caminho}`}
            aria-current={i === ativa ? "page" : undefined}
            className="flex flex-col items-center justify-center gap-0.5 text-xs font-semibold text-suave -outline-offset-2 aria-[current=page]:text-marca-700 dark:aria-[current=page]:text-marca-300"
          >
            <span className={`flex h-7 w-14 items-center justify-center rounded-full transition-colors ${i === ativa ? "bg-marca-100 dark:bg-marca-900" : ""}`}>
              <svg aria-hidden viewBox="0 0 24 24" className="size-5" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
                <path d={aba.icone} />
              </svg>
            </span>
            {aba.nome}
          </Link>
        ))}
      </nav>
    </div>
  );
}
