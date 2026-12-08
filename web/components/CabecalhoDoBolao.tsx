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

  return (
    <div className="mb-4">
      <Voltar href={bolao ? `/grupos/${bolao.grupoId}` : "/"}>{bolao ? "Grupo" : "Meus grupos"}</Voltar>
      <div className="flex items-start justify-between gap-3">
        <div className="min-w-0">
          <h1 className="truncate text-xl font-bold">{bolao?.nome ?? "Bolão"}</h1>
          {bolao && (
            <p className="text-sm text-suave">
              {NOMES_DAS_LOTERIAS[bolao.loteria]} · concurso {bolao.concurso} · {bolao.dezenasPorJogo} dezenas · {formatarMoeda(bolao.valorPorPessoa)}/pessoa
            </p>
          )}
        </div>
        {bolao && <Etiqueta tom={bolao.aceitaJogos ? "verde" : "neutro"}>{bolao.aceitaJogos ? "Aberto" : "Encerrado"}</Etiqueta>}
      </div>
      <nav aria-label="Seções do bolão" className="mt-3 grid grid-cols-4 gap-1 rounded-xl bg-borda/50 p-1">
        {ABAS.map((aba) => {
          const href = `/boloes/${id}${aba.caminho}`;
          const ativa = caminhoAtual === href;
          return (
            <Link
              key={aba.nome}
              href={href}
              aria-current={ativa ? "page" : undefined}
              className={`rounded-lg py-2 text-center text-sm font-medium transition-colors ${
                ativa ? "bg-superficie shadow-sm" : "text-suave hover:text-texto"
              }`}
            >
              {aba.nome}
            </Link>
          );
        })}
      </nav>
    </div>
  );
}
