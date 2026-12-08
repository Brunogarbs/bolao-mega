"use client";

import Link from "next/link";
import { useParams, usePathname } from "next/navigation";
import { useApi } from "@/lib/api";
import { formatarMoeda, NOMES_DAS_LOTERIAS } from "@/lib/formatos";
import type { Bolao } from "@/lib/tipos";
import { Voltar } from "./Cabecalho";
import { Etiqueta } from "./ui";

const ABAS = [
  { caminho: "", nome: "Resumo" },
  { caminho: "/jogos", nome: "Jogos" },
  { caminho: "/conferencia", nome: "Conferência" },
  { caminho: "/rateio", nome: "Rateio" },
];

export function CabecalhoDoBolao() {
  const { id } = useParams<{ id: string }>();
  const caminhoAtual = usePathname();
  const { data: bolao } = useApi<Bolao>(`pools/${id}`);
  const ativa = Math.max(0, ABAS.findIndex((aba) => caminhoAtual === `/boloes/${id}${aba.caminho}`));

  return (
    <div className="mb-4">
      <Voltar href={bolao ? `/grupos/${bolao.grupoId}` : "/"}>{bolao ? "Grupo" : "Meus grupos"}</Voltar>
      <div className="flex items-start justify-between gap-3">
        <div className="min-w-0">
          {bolao ? (
            <>
              <p className="text-xs font-bold tracking-widest text-marca-700 uppercase dark:text-marca-300">
                {NOMES_DAS_LOTERIAS[bolao.loteria]} · concurso {bolao.concurso}
              </p>
              <h1 className="truncate text-2xl font-extrabold">{bolao.nome}</h1>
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
      <nav aria-label="Seções do bolão" className="relative mt-4 grid grid-cols-4 rounded-2xl border border-borda bg-superficie-2 p-1">
        {/* Indicador que desliza até a aba ativa. */}
        <span
          aria-hidden
          className="absolute inset-y-1 left-1 w-[calc((100%-0.5rem)/4)] rounded-xl bg-superficie shadow-[0_1px_0_var(--borda),0_4px_12px_-4px_rgb(var(--sombra)/0.25)] transition-transform duration-400 ease-[var(--ease-mola)]"
          style={{ transform: `translateX(${ativa * 100}%)` }}
        />
        {ABAS.map((aba, i) => (
          <Link
            key={aba.nome}
            href={`/boloes/${id}${aba.caminho}`}
            aria-current={i === ativa ? "page" : undefined}
            className="relative z-10 rounded-xl py-2 text-center text-sm font-semibold text-suave transition-colors hover:text-texto aria-[current=page]:text-texto"
          >
            {aba.nome}
          </Link>
        ))}
      </nav>
    </div>
  );
}
