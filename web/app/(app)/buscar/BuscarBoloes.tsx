"use client";

import { useState } from "react";
import { useSWRConfig } from "swr";
import { api, useApi } from "@/lib/api";
import { formatarCodigo, formatarDataHora, formatarMoeda, NOMES_DAS_LOTERIAS, plural } from "@/lib/formatos";
import type { BolaoEncontrado } from "@/lib/tipos";
import { useEnvio } from "@/lib/useEnvio";
import { Voltar } from "@/components/Cabecalho";
import { Aviso, Botao, Campo, Carregando, Cartao, LinkBotao, Vazio } from "@/components/ui";

export function BuscarBoloes() {
  const [texto, setTexto] = useState("");
  const [procurado, setProcurado] = useState("");
  // Busca só ao enviar e sem repetir sozinha: a Api limita as buscas por minuto.
  const { data: boloes, error, isLoading, mutate } = useApi<BolaoEncontrado[]>(
    procurado ? `pools/search?q=${encodeURIComponent(procurado)}` : null,
    { shouldRetryOnError: false, revalidateOnFocus: false },
  );

  function buscar(e: React.FormEvent) {
    e.preventDefault();
    const novo = texto.trim();
    if (novo === procurado) void mutate();
    else setProcurado(novo);
  }

  return (
    <div className="flex flex-col gap-4">
      <div>
        <Voltar href="/">Meus bolões</Voltar>
        <h1 className="text-3xl font-extrabold">Buscar bolão</h1>
      </div>
      <Cartao>
        <form onSubmit={buscar} className="flex flex-col gap-3" role="search" noValidate>
          <Campo
            id="busca"
            rotulo="Código ou nome do bolão"
            type="search"
            enterKeyHint="search"
            autoComplete="off"
            maxLength={100}
            placeholder="Ex.: 4F9A-12BC ou Mega de sábado"
            value={texto}
            onChange={(e) => setTexto(e.target.value)}
            erro={error?.campo("q")}
            ajuda="Pelo nome aparecem só os bolões que o organizador deixou na busca. Pelo código, qualquer um."
          />
          <Botao type="submit" carregando={isLoading} disabled={!texto.trim()}>
            Buscar
          </Botao>
        </form>
      </Cartao>

      {error && !error.campo("q") && <Aviso tom="erro">{error.message}</Aviso>}
      {isLoading && <Carregando texto="Buscando…" linhas={2} />}
      {boloes?.length === 0 && (
        <Vazio titulo="Nenhum bolão encontrado.">Confira o nome ou peça o código a quem organiza. Ele fica no resumo do bolão.</Vazio>
      )}
      {boloes && boloes.length > 0 && (
        <ul aria-label="Bolões encontrados" className="flex flex-col gap-3">
          {boloes.map((b) => (
            <li key={b.codigo}>
              <Encontrado bolao={b} aoMudar={() => mutate()} />
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

function Encontrado({ bolao: b, aoMudar }: { bolao: BolaoEncontrado; aoMudar: () => Promise<unknown> }) {
  const { mutate } = useSWRConfig();
  const { carregando, erro, enviar } = useEnvio();

  async function pedir() {
    await enviar(() => api("join-requests", "POST", { codigo: b.codigo }));
    await Promise.all([aoMudar(), mutate("me/join-requests")]);
  }

  return (
    <Cartao>
      <p className="text-[11px] font-bold tracking-widest text-marca-700 uppercase dark:text-marca-300">
        {NOMES_DAS_LOTERIAS[b.loteria]} · {b.concurso}
      </p>
      <p className="font-display text-lg font-bold break-words">{b.nome}</p>
      <p className="text-sm text-suave">
        Organizado por <strong className="text-texto">{b.organizador}</strong> · {plural(b.pessoas, "pessoa", "pessoas")}
      </p>
      <p className="text-sm text-suave">
        {formatarMoeda(b.valorPorPessoa)} por pessoa · jogos de {b.dezenasPorJogo} dezenas · código{" "}
        <span className="font-mono whitespace-nowrap">{formatarCodigo(b.codigo)}</span>
      </p>
      {b.situacao !== "NoBolao" && (
        <p className="text-sm text-suave">
          {b.soAcompanha ? "O prazo para participar já acabou: se entrar, você só acompanha." : `Dá para participar até ${formatarDataHora(b.prazoParaPagamento)}.`}
        </p>
      )}
      <div className="mt-3 flex flex-col gap-3">
        {erro && <Aviso tom="erro">{erro.message}</Aviso>}
        {b.situacao === "NoBolao" && (
          <LinkBotao href={`/boloes/${b.bolaoId}`} variante="secundario">
            Você já está neste bolão. Abrir
          </LinkBotao>
        )}
        {b.situacao === "Pendente" && <Aviso tom="info">Pedido enviado. Você recebe um e-mail se for aceito.</Aviso>}
        {b.situacao === "Recusado" && (
          <Aviso tom="info">Seu pedido não foi aceito.{b.podePedirEm && ` Dá para pedir de novo a partir de ${formatarDataHora(b.podePedirEm)}.`}</Aviso>
        )}
        {b.situacao === "Nenhuma" && (
          <Botao onClick={pedir} carregando={carregando}>
            Pedir para entrar
          </Botao>
        )}
      </div>
    </Cartao>
  );
}
