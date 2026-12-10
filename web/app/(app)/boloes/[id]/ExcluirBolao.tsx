"use client";

import { useRouter } from "next/navigation";
import { useRef, useState } from "react";
import { useSWRConfig } from "swr";
import { api } from "@/lib/api";
import { NOMES_DAS_LOTERIAS, plural } from "@/lib/formatos";
import type { Bolao } from "@/lib/tipos";
import { useEnvio } from "@/lib/useEnvio";
import { Aviso, Botao } from "@/components/ui";

/** Tempo do bilhete se rasgando antes de voltar para a lista (igual ao `.rasgado` do CSS). */
const TEMPO_DO_RASGO = 750;

/** Excluir é definitivo e só o criador pode: confirma mostrando o que vai embora junto. */
export function ExcluirBolao({ bolao }: { bolao: Bolao }) {
  const dialogo = useRef<HTMLDialogElement>(null);
  const router = useRouter();
  const { mutate } = useSWRConfig();
  const [rasgado, setRasgado] = useState(false);
  const { carregando, erro, enviar, limparErro } = useEnvio();

  async function excluir() {
    const ok = await enviar(async () => {
      await api(`pools/${bolao.id}`, "DELETE");
      return true;
    });
    if (!ok) return;
    setRasgado(true);
    await Promise.all([mutate("pools"), mutate("me/games"), new Promise((pronto) => setTimeout(pronto, TEMPO_DO_RASGO))]);
    router.replace("/");
  }

  return (
    <div className="flex justify-center pt-2">
      <Botao
        variante="fantasma"
        className="text-red-700 hover:bg-red-50 dark:text-red-300 dark:hover:bg-red-950/40"
        onClick={() => {
          limparErro();
          dialogo.current?.showModal();
        }}
      >
        Excluir bolão
      </Botao>
      <dialog
        ref={dialogo}
        aria-labelledby="titulo-excluir"
        // Depois de confirmado, Esc não fecha: a exclusão já foi.
        onCancel={(e) => {
          if (carregando || rasgado) e.preventDefault();
        }}
        className="dialogo m-auto w-[min(26rem,calc(100vw-2rem))] overflow-visible rounded-2xl border border-borda bg-superficie p-5 text-texto shadow-2xl"
      >
        <div aria-hidden className={`relative mb-4 ${rasgado ? "rasgado" : ""}`}>
          <MeiaFolha bolao={bolao} lado="esquerda" />
          <MeiaFolha bolao={bolao} lado="direita" />
        </div>
        <h2 id="titulo-excluir" className="text-lg font-bold">
          {rasgado ? "Bolão excluído" : `Excluir “${bolao.nome}”?`}
        </h2>
        <p className="mt-1 text-sm text-suave">
          Vão embora {plural(bolao.jogosCadastrados, "jogo", "jogos")}, {plural(bolao.participantes.length, "participante", "participantes")}, os bilhetes
          anexados e os registros de pagamento, para todo mundo. Não dá para desfazer.
        </p>
        {erro && <Aviso tom="erro" className="mt-3">{erro.message}</Aviso>}
        <div className="mt-4 flex gap-2">
          <Botao variante="secundario" className="flex-1" disabled={carregando || rasgado} onClick={() => dialogo.current?.close()}>
            Manter bolão
          </Botao>
          <Botao variante="perigo" className="flex-1" carregando={carregando} disabled={rasgado} onClick={excluir}>
            Excluir
          </Botao>
        </div>
      </dialog>
    </div>
  );
}

/** Metade do bilhete; as duas sobrepostas formam um inteiro até rasgar. */
function MeiaFolha({ bolao, lado }: { bolao: Bolao; lado: "esquerda" | "direita" }) {
  return (
    <div className={`meia-folha meia-folha-${lado} rounded-xl bg-superficie-2 px-5 py-3 ${lado === "direita" ? "absolute inset-0" : ""}`}>
      <p className="text-xs font-bold tracking-widest text-marca-700 uppercase dark:text-marca-300">
        {NOMES_DAS_LOTERIAS[bolao.loteria]} · {bolao.concurso}
      </p>
      <p className="line-clamp-2 break-words font-display text-lg font-bold">{bolao.nome}</p>
    </div>
  );
}
