"use client";

import Link from "next/link";
import { useApi } from "@/lib/api";
import { NOMES_DAS_LOTERIAS } from "@/lib/formatos";
import type { MeuJogo } from "@/lib/tipos";
import { Voltar } from "@/components/Cabecalho";
import { Dezenas } from "@/components/dezenas";
import { ErroAoCarregar } from "@/components/Erro";
import { Carregando, Cartao, Vazio } from "@/components/ui";

export function MeusJogos() {
  const { data: jogos, error, mutate } = useApi<MeuJogo[]>("me/games");
  if (error) return <ErroAoCarregar erro={error} tentarDeNovo={() => mutate()} />;
  if (!jogos) return <Carregando />;

  // Agrupa por bolão, mantendo a ordem da Api.
  const porBolao = new Map<string, MeuJogo[]>();
  for (const j of jogos) porBolao.set(j.bolaoId, [...(porBolao.get(j.bolaoId) ?? []), j]);

  return (
    <div className="flex flex-col gap-4">
      <div>
        <Voltar href="/">Meus grupos</Voltar>
        <h1 className="text-xl font-bold">Meus jogos</h1>
      </div>
      {jogos.length === 0 ? (
        <Vazio titulo="Você ainda não cadastrou jogos." />
      ) : (
        [...porBolao.values()].map((lista) => {
          const b = lista[0];
          return (
            <Cartao key={b.bolaoId}>
              <Link href={`/boloes/${b.bolaoId}`} className="mb-3 block">
                <p className="font-semibold">{b.bolaoNome}</p>
                <p className="text-sm text-suave">
                  {b.grupoNome} · {NOMES_DAS_LOTERIAS[b.loteria]} {b.concurso}
                </p>
              </Link>
              <ul className="flex flex-col gap-3">
                {lista.map((j) => (
                  <li key={j.jogoId} className="flex items-center gap-3">
                    <span className="tabular w-14 shrink-0 text-sm text-suave">Jogo {j.numero}</span>
                    <Dezenas dezenas={j.dezenas} pequena />
                  </li>
                ))}
              </ul>
            </Cartao>
          );
        })
      )}
    </div>
  );
}
