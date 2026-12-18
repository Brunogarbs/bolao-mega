"use client";

import type { ReactNode } from "react";
import type { PessoaComJogos } from "@/lib/jogosPorPessoa";

const PILULA = "min-h-11 rounded-full border font-semibold transition-colors";
const ATIVA = "border-marca-600 bg-marca-600 text-white";
const INATIVA = "border-contorno bg-superficie hover:border-marca-500";

/**
 * Filtro dos jogos por pessoa: Todos, Meus e uma lista com o resto, para não crescer com o bolão.
 * Uma linha no computador; no celular a lista fica na linha de baixo, para o nome caber.
 * `selecionada` nula = todos.
 */
export function FiltroPorPessoa({
  pessoas,
  total,
  selecionada,
  aoSelecionar,
  euId,
}: {
  pessoas: PessoaComJogos[];
  total: number;
  selecionada: string | null;
  aoSelecionar: (participacaoId: string | null) => void;
  /** Minha participação, para a opção "Meus". */
  euId?: string | null;
}) {
  if (pessoas.length < 2) return null;
  const eu = pessoas.find((p) => p.participacaoId === euId);
  const outros = pessoas.filter((p) => p !== eu);
  const comJogos = outros.filter((p) => p.jogos > 0);
  const semJogos = outros.filter((p) => p.jogos === 0);
  const outro = outros.find((p) => p.participacaoId === selecionada);

  return (
    <div role="group" aria-label="Filtrar jogos por pessoa" className="mb-2 flex flex-wrap gap-2 sm:flex-nowrap">
      <Opcao ativa={selecionada === null} onClick={() => aoSelecionar(null)} jogos={total}>
        Todos
      </Opcao>
      {eu && (
        <Opcao ativa={selecionada === eu.participacaoId} onClick={() => aoSelecionar(eu.participacaoId)} jogos={eu.jogos}>
          Meus
        </Opcao>
      )}
      <div className="relative min-w-0 basis-full sm:max-w-72 sm:flex-1 sm:basis-0">
        <select
          aria-label="Ver os jogos de outra pessoa"
          value={outro?.participacaoId ?? ""}
          onChange={(e) => aoSelecionar(e.target.value || null)}
          className={`${PILULA} w-full cursor-pointer appearance-none truncate pr-8 pl-3.5 text-base ${outro ? ATIVA : INATIVA}`}
        >
          <option value="" disabled hidden>
            {eu ? "Outra pessoa" : "Uma pessoa"}
          </option>
          {comJogos.length > 0 && <Grupo titulo="Com jogos" pessoas={comJogos} />}
          {semJogos.length > 0 && <Grupo titulo="Sem jogos" pessoas={semJogos} />}
        </select>
        <svg
          aria-hidden
          viewBox="0 0 24 24"
          className={`pointer-events-none absolute top-1/2 right-3 size-4 -translate-y-1/2 ${outro ? "text-white" : "text-suave"}`}
          fill="none"
          stroke="currentColor"
          strokeWidth="2.5"
          strokeLinecap="round"
          strokeLinejoin="round"
        >
          <path d="M6 9l6 6 6-6" />
        </svg>
      </div>
    </div>
  );
}

function Grupo({ titulo, pessoas }: { titulo: string; pessoas: PessoaComJogos[] }) {
  // Cor própria: no computador a lista herdaria o branco da pílula ativa.
  return (
    <optgroup label={titulo} className="bg-superficie text-texto">
      {pessoas.map((p) => (
        <option key={p.participacaoId} value={p.participacaoId} className="bg-superficie text-texto">
          {p.jogos > 0 ? `${p.nome} (${p.jogos})` : p.nome}
        </option>
      ))}
    </optgroup>
  );
}

function Opcao({ ativa, onClick, jogos, children }: { ativa: boolean; onClick: () => void; jogos: number; children: ReactNode }) {
  return (
    <button type="button" aria-pressed={ativa} onClick={onClick} className={`${PILULA} inline-flex flex-1 items-center justify-center gap-1.5 sm:flex-none px-3.5 text-sm ${ativa ? ATIVA : INATIVA}`}>
      {children}
      <span className={`tabular text-xs ${ativa ? "text-white" : "text-suave"}`}>
        {jogos}
        <span className="sr-only"> jogos</span>
      </span>
    </button>
  );
}
