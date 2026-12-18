"use client";

import Link from "next/link";
import { useApi } from "@/lib/api";
import { erroQueImpede } from "@/lib/erros";
import { NOMES_DAS_LOTERIAS } from "@/lib/formatos";
import type { MeuJogo } from "@/lib/tipos";
import { Voltar } from "@/components/Cabecalho";
import { Dezenas } from "@/components/dezenas";
import { ErroAoCarregar, SemAtualizar } from "@/components/Erro";
import { Carregando, Cartao, Etiqueta, Vazio } from "@/components/ui";

export function MeusJogos() {
  const { data: jogos, error, mutate } = useApi<MeuJogo[]>("me/games");
  const erro = erroQueImpede(error, jogos);
  if (erro) return <ErroAoCarregar erro={erro} tentarDeNovo={() => mutate()} />;
  if (!jogos) return <Carregando />;

  // Agrupa por bolão, mantendo a ordem da Api.
  const porBolao = new Map<string, MeuJogo[]>();
  for (const j of jogos) porBolao.set(j.bolaoId, [...(porBolao.get(j.bolaoId) ?? []), j]);

  return (
    <div className="flex flex-col gap-4">
      <SemAtualizar erro={error} tentarDeNovo={() => mutate()} />
      <div>
        <Voltar href="/">Meus bolões</Voltar>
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
                  {NOMES_DAS_LOTERIAS[b.loteria]} {b.concurso}
                </p>
              </Link>
              <ul className="flex flex-col gap-3">
                {lista.map((j) => (
                  <li key={j.jogoId} className="flex items-center gap-3">
                    <span className="tabular w-14 shrink-0 text-sm text-suave">Jogo {j.numero}</span>
                    <Dezenas dezenas={j.dezenas} pequena />
                    {j.apostadoEm && (
                      <span className="ml-auto shrink-0">
                        <Etiqueta tom="verde">Apostado ✓</Etiqueta>
                      </span>
                    )}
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
