"use client";

import type { PessoaComJogos } from "@/lib/jogosPorPessoa";

/** Botões para ver só os jogos de uma pessoa. `selecionada` nula = todos. */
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
  aoSelecionar: (usuarioId: string | null) => void;
  euId?: string;
}) {
  if (pessoas.length < 2) return null;
  return (
    <div role="group" aria-label="Filtrar jogos por pessoa" className="mb-2 flex flex-wrap gap-2">
      <Opcao ativa={selecionada === null} onClick={() => aoSelecionar(null)} nome="Todos" jogos={total} />
      {pessoas.map((p) => (
        <Opcao
          key={p.usuarioId}
          ativa={selecionada === p.usuarioId}
          onClick={() => aoSelecionar(selecionada === p.usuarioId ? null : p.usuarioId)}
          nome={p.usuarioId === euId ? "Você" : p.nome}
          jogos={p.jogos}
          inicial={p.nome.trim().charAt(0).toUpperCase()}
        />
      ))}
    </div>
  );
}

function Opcao({ ativa, onClick, nome, jogos, inicial }: { ativa: boolean; onClick: () => void; nome: string; jogos: number; inicial?: string }) {
  const cores = ativa
    ? "border-marca-600 bg-marca-600 text-white shadow-[0_6px_16px_-6px_rgb(17_131_74/0.7)]"
    : "border-borda-forte bg-superficie hover:border-marca-500";
  return (
    <button
      type="button"
      aria-pressed={ativa}
      onClick={onClick}
      className={`inline-flex min-h-11 max-w-full items-center gap-2 rounded-full border py-1 pr-3 text-sm transition-all duration-300 ease-[var(--ease-mola)] hover:-translate-y-0.5 active:scale-95 ${
        inicial ? "pl-1.5" : "pl-4"
      } ${cores} ${jogos === 0 && !ativa ? "border-dashed font-normal text-suave" : "font-semibold"}`}
    >
      {inicial && (
        <span aria-hidden className={`bola size-7 shrink-0 text-xs ${ativa ? "bola-ouro" : "bola-verde"}`}>
          {inicial}
        </span>
      )}
      <span className="truncate">{nome}</span>
      <span className={`tabular text-xs ${ativa ? "text-white" : "text-suave"}`}>
        {jogos}
        <span className="sr-only"> jogos</span>
      </span>
    </button>
  );
}
