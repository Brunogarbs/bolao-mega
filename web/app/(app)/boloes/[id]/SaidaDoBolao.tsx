"use client";

import { useRouter } from "next/navigation";
import { useRef, useState } from "react";
import { useSWRConfig } from "swr";
import { api, useApi } from "@/lib/api";
import { plural } from "@/lib/formatos";
import type { Bolao, Jogo, Membro } from "@/lib/tipos";
import { useEnvio } from "@/lib/useEnvio";
import { Aviso, Botao } from "@/components/ui";

/** Sair do bolão (`souEu`) ou remover alguém: o botão e a confirmação com o que vai embora. Quem decide se pode é a Api. */
export function SaidaDoBolao({ bolao, membro, souEu, aoMudar }: { bolao: Bolao; membro: Membro; souEu: boolean; aoMudar?: () => void }) {
  const dialogo = useRef<HTMLDialogElement>(null);
  const router = useRouter();
  const { mutate } = useSWRConfig();
  const [aberto, setAberto] = useState(false);
  const { data: jogos } = useApi<Jogo[]>(aberto ? `pools/${bolao.id}/games` : null);
  const { carregando, erro, enviar, limparErro } = useEnvio();

  const quantos = jogos?.filter((j) => j.autorId === membro.usuarioId).length ?? 0;
  const pagou = bolao.participantes.some((p) => p.usuarioId === membro.usuarioId && p.pagou);
  const impedimento = pagou
    ? souEu
      ? "Seu pagamento está registrado. Peça ao organizador para devolver o valor e tocar em Desfazer; depois você pode sair."
      : "O pagamento está registrado. Devolva o valor e toque em Desfazer no pagamento; depois dá para remover."
    : quantos > 0 && !bolao.aceitaJogos
      ? `O prazo dos jogos já acabou e eles podem ter sido apostados. ${souEu ? "Como você tem jogos, continua" : "Como tem jogos, a pessoa continua"} no bolão.`
      : null;

  async function confirmar() {
    const ok = await enviar(async () => {
      await api(`pools/${bolao.id}/members/${membro.usuarioId}`, "DELETE");
      return true;
    });
    if (!ok) return;
    dialogo.current?.close();
    if (souEu) {
      router.replace("/");
      await Promise.all([mutate("pools"), mutate("me/games"), mutate("join-requests")]);
    } else {
      aoMudar?.();
      await Promise.all([mutate("pools"), mutate(`pools/${bolao.id}/games`)]);
    }
  }

  function abrir() {
    limparErro();
    setAberto(true);
    dialogo.current?.showModal();
  }

  const idDoTitulo = `titulo-saida-${souEu ? "eu" : membro.usuarioId}`;
  return (
    <>
      {souEu ? (
        <div className="flex justify-center pt-2">
          <Botao variante="fantasma" className="text-red-700 hover:bg-red-50 dark:text-red-300 dark:hover:bg-red-950/40" onClick={abrir}>
            Sair do bolão
          </Botao>
        </div>
      ) : (
        <Botao
          variante="fantasma"
          className="px-3 text-xs text-red-700 hover:bg-red-50 dark:text-red-300 dark:hover:bg-red-950/40"
          aria-label={`Remover ${membro.nome} do bolão`}
          onClick={abrir}
        >
          Remover
        </Botao>
      )}
      <dialog
        ref={dialogo}
        aria-labelledby={idDoTitulo}
        onCancel={(e) => {
          if (carregando) e.preventDefault();
        }}
        onClose={() => setAberto(false)}
        className="dialogo m-auto w-[min(26rem,calc(100vw-2rem))] rounded-2xl border border-borda bg-superficie p-5 text-texto shadow-2xl"
      >
        <h2 id={idDoTitulo} className="text-lg font-bold break-words">
          {souEu ? `Sair de “${bolao.nome}”?` : `Remover ${membro.nome}?`}
        </h2>
        {impedimento ? (
          <Aviso tom="alerta" className="mt-3">
            {impedimento}
          </Aviso>
        ) : (
          <p className="mt-1 text-sm text-suave">
            {quantos > 0 && `${plural(quantos, "jogo vai", "jogos vão")} embora junto, sem como desfazer. `}
            {souEu
              ? "Você deixa de ver o bolão. Para voltar, precisa de um convite ou da aprovação do organizador."
              : "A pessoa deixa de ver o bolão. Os links de convite já gerados param de valer, para ela não voltar por eles; gere outro se for chamar mais gente."}
          </p>
        )}
        {erro && <Aviso tom="erro" className="mt-3">{erro.message}</Aviso>}
        <div className="mt-4 flex gap-2">
          <Botao variante="secundario" className="flex-1" disabled={carregando} onClick={() => dialogo.current?.close()}>
            {impedimento ? "Entendi" : souEu ? "Ficar" : "Cancelar"}
          </Botao>
          {!impedimento && (
            <Botao variante="perigo" className="flex-1" carregando={carregando} disabled={!jogos && !erro} onClick={confirmar}>
              {souEu ? "Sair" : "Remover"}
            </Botao>
          )}
        </div>
      </dialog>
    </>
  );
}
