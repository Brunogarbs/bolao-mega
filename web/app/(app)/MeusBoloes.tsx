"use client";

import Link from "next/link";
import { useState } from "react";
import { useApi } from "@/lib/api";
import { erroQueImpede } from "@/lib/erros";
import { formatarDataHora, formatarMoeda, NOMES_DAS_LOTERIAS, plural } from "@/lib/formatos";
import type { BolaoResumo } from "@/lib/tipos";
import { useApiUsuario } from "@/lib/useUsuario";
import { Inclinavel } from "@/components/efeitos";
import { ErroAoCarregar, SemAtualizar } from "@/components/Erro";
import { Carregando, Etiqueta, LinkBotao, Vazio } from "@/components/ui";
import { PedidosParaAprovar } from "@/components/PedidosParaAprovar";
import { BoasVindas } from "./BoasVindas";
import { ConvitesRecebidos } from "./ConvitesRecebidos";
import { MeusPedidos } from "./MeusPedidos";

export function MeusBoloes() {
  const { data: boloes, error, mutate } = useApi<BolaoResumo[]>("pools");
  const eu = useApiUsuario();
  const [agora] = useState(() => Date.now());

  const erro = erroQueImpede(error, boloes);
  if (erro) return <ErroAoCarregar erro={erro} tentarDeNovo={() => mutate()} />;
  if (!boloes) return <Carregando />;

  return (
    <div className="flex flex-col gap-5">
      <SemAtualizar erro={error} tentarDeNovo={() => mutate()} />
      <div className="surgir flex items-end justify-between gap-3">
        <div>
          <p className="text-sm text-suave">{eu ? `Olá, ${eu.nome.split(" ")[0]}!` : "Olá!"}</p>
          <h1 className="text-3xl font-extrabold">Meus bolões</h1>
        </div>
        <LinkBotao href="/boloes/novo">
          <span aria-hidden className="text-lg leading-none">+</span> Novo bolão
        </LinkBotao>
      </div>

      <LinkBotao href="/buscar" variante="secundario" className="surgir">
        Buscar bolão por código ou nome
      </LinkBotao>

      <BoasVindas />
      <PedidosParaAprovar />
      <ConvitesRecebidos />
      <MeusPedidos />

      {boloes.length === 0 ? (
        <Vazio titulo="Você ainda não está em nenhum bolão.">Crie um bolão, busque pelo código ou nome, ou peça o link de convite a quem organiza.</Vazio>
      ) : (
        <ul className="flex flex-col gap-4">
          {boloes.map((b, i) => (
            <li key={b.id} className="surgir" style={{ "--i": i + 1 } as React.CSSProperties}>
              <Bilhete bolao={b} aberto={new Date(b.prazoParaJogos).getTime() > agora} />
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

function Bilhete({ bolao: b, aberto }: { bolao: BolaoResumo; aberto: boolean }) {
  return (
    <Inclinavel className="sombra-bilhete">
      <Link href={`/boloes/${b.id}`} className="bilhete brilho-do-mouse group block rounded-2xl bg-superficie px-6 py-5">
        <div className="flex items-start justify-between gap-3">
          <div className="min-w-0">
            <p className="text-xs font-bold tracking-widest text-marca-700 uppercase dark:text-marca-300">
              {NOMES_DAS_LOTERIAS[b.loteria]} · {b.concurso}
            </p>
            <p className="line-clamp-2 break-words font-display text-xl font-bold">{b.nome}</p>
            <p className="text-sm text-suave">
              {plural(b.participantes, "participante", "participantes")} · {plural(b.jogosCadastrados, "jogo", "jogos")} de {b.dezenasPorJogo} dezenas
            </p>
          </div>
          <div className="flex shrink-0 flex-col items-end gap-1.5">
            <Etiqueta tom={aberto ? "verde" : "neutro"}>{aberto ? "Aberto" : "Encerrado"}</Etiqueta>
            {b.meuPapel !== "Membro" && <Etiqueta>{b.meuPapel}</Etiqueta>}
          </div>
        </div>
        <div className="picote my-3.5" />
        <div className="flex items-center justify-between gap-3 text-sm">
          <span className="text-suave">
            {aberto ? "Jogos até " : "Encerrado em "}
            <span className="tabular text-texto">{formatarDataHora(b.prazoParaJogos)}</span>
          </span>
          <span className="flex items-center gap-2">
            <span className="tabular font-display text-base font-bold">{formatarMoeda(b.valorPorPessoa)}</span>
            <span aria-hidden className="text-suave transition-transform duration-300 group-hover:translate-x-1 group-hover:text-marca-600">
              →
            </span>
          </span>
        </div>
      </Link>
    </Inclinavel>
  );
}
