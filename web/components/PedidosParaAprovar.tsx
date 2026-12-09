"use client";

import { useSWRConfig } from "swr";
import { api, useApi } from "@/lib/api";
import { formatarDataHora } from "@/lib/formatos";
import type { PedidoParaAprovar } from "@/lib/tipos";
import { useEnvio } from "@/lib/useEnvio";
import { Aviso, Botao, Cartao } from "./ui";

/** Quem pediu para entrar nos bolões que organizo (ou só em um). Sem pedidos, não mostra nada. */
export function PedidosParaAprovar({ bolaoId }: { bolaoId?: string }) {
  const { data } = useApi<PedidoParaAprovar[]>("join-requests");
  const pedidos = data?.filter((p) => !bolaoId || p.bolaoId === bolaoId);
  if (!pedidos?.length) return null;
  return (
    <section aria-label="Pedidos para entrar" className="flex flex-col gap-3">
      {pedidos.map((p) => (
        <Pedido key={p.id} pedido={p} />
      ))}
    </section>
  );
}

function Pedido({ pedido: p }: { pedido: PedidoParaAprovar }) {
  const { mutate } = useSWRConfig();
  const aprovacao = useEnvio();
  const recusa = useEnvio();
  const erro = aprovacao.erro ?? recusa.erro;

  async function responder(envio: typeof aprovacao, resposta: "approve" | "reject") {
    const ok = await envio.enviar(async () => {
      await api(`join-requests/${p.id}/${resposta}`, "POST");
      return true;
    });
    // Com erro o pedido fica na tela com a explicação (outro organizador pode ter respondido antes).
    if (ok) await Promise.all([mutate("join-requests"), mutate(`pools/${p.bolaoId}`), mutate("pools")]);
  }

  return (
    <Cartao className="border-ouro-400">
      <p className="text-sm text-suave">
        <strong className="text-texto">{p.nome}</strong> (@{p.usuario}) quer entrar em
      </p>
      <p className="truncate font-display text-lg font-bold">{p.bolao}</p>
      <p className="text-sm text-suave">Pediu em {formatarDataHora(p.pedidoEm)}</p>
      {erro && <Aviso tom="erro" className="mt-3">{erro.message}</Aviso>}
      <div className="mt-3 flex gap-2">
        <Botao variante="secundario" className="flex-1" carregando={recusa.carregando} disabled={aprovacao.carregando} onClick={() => responder(recusa, "reject")}>
          Recusar
        </Botao>
        <Botao className="flex-1" carregando={aprovacao.carregando} disabled={recusa.carregando} onClick={() => responder(aprovacao, "approve")}>
          Aprovar
        </Botao>
      </div>
    </Cartao>
  );
}
