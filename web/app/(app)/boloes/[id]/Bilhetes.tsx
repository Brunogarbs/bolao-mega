"use client";

import Image from "next/image";
import { useRef, useState, type ChangeEvent } from "react";
import { api, baixar, useApi } from "@/lib/api";
import { chavesDeEnvio } from "@/lib/chaveDeEnvio";
import type { ConteudoDoBilhete } from "@/lib/bilhetesRepetidos";
import { prepararBilhete } from "@/lib/foto";
import { formatarDataHora, plural } from "@/lib/formatos";
import { podeOrganizar, type Bilhete, type Bolao } from "@/lib/tipos";
import { useEnvio } from "@/lib/useEnvio";
import { Aviso, Botao, Cartao, TituloDoCartao } from "@/components/ui";
import { ConferirBilhetes, type ArquivoParaLer, type PedidoDeConferencia } from "./ConferirBilhetes";

/**
 * A prova de que as apostas foram feitas: organizador anexa a foto ou o PDF, todos do bolão abrem. Ao anexar, os jogos
 * são lidos do bilhete para marcar os apostados.
 */
export function Bilhetes({ bolao }: { bolao: Bolao }) {
  const { data: bilhetes, error, mutate } = useApi<Bilhete[]>(`pools/${bolao.id}/tickets`);
  const { carregando, erro, enviar } = useEnvio();
  const campo = useRef<HTMLInputElement>(null);
  const [chaveDe] = useState(chavesDeEnvio);
  const [conferencia, setConferencia] = useState<PedidoDeConferencia | null>(null);
  const [lidos] = useState(() => new Map<string, ConteudoDoBilhete>());
  const [marcados, setMarcados] = useState(0);
  const [listaAberta, setListaAberta] = useState(false);
  const organiza = podeOrganizar(bolao.meuPapel);

  const paraLer = (b: Bilhete, posicao: number): ArquivoParaLer => ({
    id: b.id,
    nome: `Bilhete ${posicao + 1}`,
    baixar: () => baixar(`pools/${bolao.id}/tickets/${b.id}`),
  });

  function conferir(pedido: PedidoDeConferencia) {
    setMarcados(0);
    setConferencia(pedido);
  }

  async function anexar(e: ChangeEvent<HTMLInputElement>) {
    const escolhidos = [...(e.target.files ?? [])];
    e.target.value = "";
    if (escolhidos.length === 0) return;
    // Pelo Id: escolher de novo um arquivo que já chegou não cria outro bilhete.
    const anexados = new Map<string, File>();
    await enviar(async () => {
      for (const arquivo of escolhidos) {
        const corpo = new FormData();
        corpo.set("arquivo", await prepararBilhete(arquivo));
        // Se a internet cair no meio e a pessoa escolher de novo, os que já chegaram não se repetem.
        const chave = chaveDe(`${arquivo.name}:${arquivo.size}:${arquivo.lastModified}`);
        if (chave) corpo.set("chaveDeEnvio", chave);
        const { id } = await api<{ id: string }>(`pools/${bolao.id}/tickets`, "POST", corpo);
        anexados.set(id, arquivo);
      }
    });
    // Mesmo com erro no meio, os anteriores já foram.
    const atuais = ((await mutate().catch(() => undefined)) ?? []).map(paraLer);
    if (anexados.size === 0 || bolao.jogosCadastrados === 0) return;
    conferir({
      // Lê o original, com mais definição do que a foto reduzida que foi enviada.
      arquivos: [...anexados].map(([id, arquivo]) => {
        const naLista = atuais.find((b) => b.id === id);
        return { id, nome: naLista ? `${naLista.nome} (${arquivo.name})` : arquivo.name, baixar: async () => arquivo };
      }),
      anteriores: atuais.filter((b) => !anexados.has(b.id)),
      todos: false,
    });
  }

  return (
    <Cartao>
      <TituloDoCartao
        acao={
          bilhetes &&
          bilhetes.length > 0 && (
            <Botao
              variante="fantasma"
              className="px-2 text-sm"
              onClick={() => setListaAberta((a) => !a)}
              aria-expanded={listaAberta}
              aria-label={`${listaAberta ? "Recolher" : "Ver"} arquivos dos bilhetes`}
            >
              {listaAberta ? "Recolher" : "Ver arquivos"}
            </Botao>
          )
        }
      >
        Bilhetes da lotérica{bilhetes && bilhetes.length > 0 ? ` (${bilhetes.length})` : ""}
      </TituloDoCartao>
      {error && !bilhetes && <Aviso tom="erro">{error.message}</Aviso>}
      {bilhetes?.length === 0 && (
        <p className="text-sm text-suave">
          {organiza ? "Depois de apostar, anexe a foto ou o PDF de cada bilhete para todo mundo ver." : "O organizador ainda não anexou nenhum bilhete."}
        </p>
      )}
      {listaAberta && bilhetes && bilhetes.length > 0 && (
        <ul className="divide-y divide-borda">
          {bilhetes.map((b, i) => (
            <LinhaDoBilhete key={b.id} bolaoId={bolao.id} bilhete={b} nome={`Bilhete ${i + 1}`} aoMudar={() => mutate()} />
          ))}
        </ul>
      )}
      {organiza && (
        <div className="mt-3 flex flex-col gap-2">
          {erro && <Aviso tom="erro">{erro.campo("arquivo") ?? erro.message}</Aviso>}
          <input
            ref={campo}
            type="file"
            accept="image/jpeg,image/png,image/webp,application/pdf"
            multiple
            aria-label="Foto ou PDF do bilhete"
            onChange={anexar}
            className="hidden"
          />
          <Botao variante="secundario" carregando={carregando} onClick={() => campo.current?.click()}>
            {carregando ? "Enviando…" : "Anexar foto ou PDF"}
          </Botao>
          {bilhetes && bilhetes.length > 0 && bolao.jogosCadastrados > 0 && (
            <Botao
              variante="secundario"
              disabled={carregando}
              onClick={() => conferir({ arquivos: bilhetes.map(paraLer), anteriores: [], todos: true })}
            >
              Conferir jogos com os bilhetes
            </Botao>
          )}
          {marcados > 0 && <Aviso tom="sucesso">{plural(marcados, "jogo marcado como apostado", "jogos marcados como apostados")}.</Aviso>}
          <p className="text-xs text-suave">Os jogos são lidos do bilhete, e você confirma quais marcar como apostados.</p>
          <p className="text-xs text-suave">
            Se o comprovante mostrar seu CPF, cubra antes: todos do bolão veem. Guarde o bilhete original, é ele que vale para receber o prêmio.
          </p>
        </div>
      )}
      {conferencia && <ConferirBilhetes bolao={bolao} pedido={conferencia} lidos={lidos} aoFechar={() => setConferencia(null)} aoMarcar={setMarcados} />}
    </Cartao>
  );
}

function LinhaDoBilhete({ bolaoId, bilhete: b, nome, aoMudar }: { bolaoId: string; bilhete: Bilhete; nome: string; aoMudar: () => Promise<unknown> }) {
  const dialogo = useRef<HTMLDialogElement>(null);
  const [aberto, setAberto] = useState(false);
  const [falhou, setFalhou] = useState(false);
  const [confirmando, setConfirmando] = useState(false);
  const { carregando, erro, enviar } = useEnvio();
  const endereco = `/api/pools/${bolaoId}/tickets/${b.id}`;
  const ehFoto = b.tipoDeConteudo.startsWith("image/");
  const classeDaAcao = "inline-flex min-h-11 items-center px-2 text-sm font-semibold";

  async function excluir() {
    const ok = await enviar(async () => {
      await api(`pools/${bolaoId}/tickets/${b.id}`, "DELETE");
      return true;
    });
    if (ok) await aoMudar();
  }

  function ver() {
    setFalhou(false);
    setAberto(true);
    dialogo.current?.showModal();
  }

  return (
    <li className="py-2">
      <div className="flex items-center justify-between gap-3">
        <div className="min-w-0">
          <p className="font-semibold">
            {nome} <span className="text-xs font-normal text-suave">{ehFoto ? "foto" : "PDF"}</span>
          </p>
          <p className="text-xs text-suave">
            {b.enviadoPor} anexou em {formatarDataHora(b.enviadoEm)}
          </p>
        </div>
        <div className="flex shrink-0 items-center">
          {ehFoto ? (
            <button type="button" aria-label={`Ver ${nome}`} className={`${classeDaAcao} text-marca-700 dark:text-marca-300`} onClick={ver}>
              Ver
            </button>
          ) : (
            <a href={endereco} target="_blank" rel="noopener" aria-label={`Abrir ${nome}`} className={`${classeDaAcao} text-marca-700 dark:text-marca-300`}>
              Abrir
            </a>
          )}
          {b.possoExcluir && !confirmando && (
            <button type="button" aria-label={`Excluir ${nome}`} onClick={() => setConfirmando(true)} className={`${classeDaAcao} text-red-700 dark:text-red-300`}>
              Excluir
            </button>
          )}
        </div>
      </div>
      {confirmando && (
        <div className="mt-2 flex items-center gap-2">
          <p className="flex-1 text-sm">Excluir {nome.toLowerCase()}?</p>
          <Botao variante="secundario" className="px-3 text-xs" disabled={carregando} onClick={() => setConfirmando(false)}>
            Manter
          </Botao>
          <Botao variante="perigo" className="px-3 text-xs" carregando={carregando} onClick={excluir}>
            Excluir
          </Botao>
        </div>
      )}
      {erro && <Aviso tom="erro" className="mt-2">{erro.message}</Aviso>}
      {ehFoto && (
        <dialog
          ref={dialogo}
          aria-label={nome}
          onClose={() => setAberto(false)}
          className="dialogo m-auto w-[min(44rem,calc(100vw-2rem))] rounded-2xl border border-borda bg-superficie p-3 text-texto shadow-2xl"
        >
          {aberto && !falhou && (
            <div className="relative h-[65dvh]">
              {/* Sem o otimizador do Next: o arquivo é privado e só abre com a sessão da pessoa. */}
              <Image unoptimized fill src={endereco} alt={`Foto do ${nome.toLowerCase()}`} onError={() => setFalhou(true)} className="rounded-xl object-contain" />
            </div>
          )}
          {falhou && <Aviso tom="erro">Não foi possível abrir a foto. Feche e tente de novo.</Aviso>}
          <div className="mt-3 flex gap-2">
            <a
              href={endereco}
              target="_blank"
              rel="noopener"
              className="inline-flex min-h-11 flex-1 items-center justify-center rounded-xl border border-borda text-center text-sm font-semibold"
            >
              Tamanho real
            </a>
            <Botao className="flex-1" onClick={() => dialogo.current?.close()}>
              Fechar
            </Botao>
          </div>
        </dialog>
      )}
    </li>
  );
}
