"use client";

import { api, useApi } from "@/lib/api";
import { NOMES_DAS_LOTERIAS } from "@/lib/formatos";
import type { MeuPedido } from "@/lib/tipos";
import { useEnvio } from "@/lib/useEnvio";
import { Aviso, Botao, Cartao } from "@/components/ui";

/** Pedidos que fiz e ainda não foram respondidos. */
export function MeusPedidos() {
  const { data: pedidos, mutate } = useApi<MeuPedido[]>("me/join-requests");
  if (!pedidos?.length) return null;
  return (
    <section aria-label="Meus pedidos para entrar" className="flex flex-col gap-3">
      {pedidos.map((p) => (
        <Pedido key={p.id} pedido={p} aoMudar={() => mutate()} />
      ))}
    </section>
  );
}

function Pedido({ pedido: p, aoMudar }: { pedido: MeuPedido; aoMudar: () => Promise<unknown> }) {
  const { carregando, erro, enviar } = useEnvio();

  async function cancelar() {
    const ok = await enviar(async () => {
      await api(`me/join-requests/${p.id}`, "DELETE");
      return true;
    });
    if (ok) await aoMudar();
  }

  return (
    <Cartao>
      <div className="flex items-center justify-between gap-3">
        <div className="min-w-0">
          <p className="line-clamp-2 break-words font-display font-bold">{p.bolao}</p>
          <p className="text-sm text-suave">
            {NOMES_DAS_LOTERIAS[p.loteria]} · {p.concurso} · esperando o organizador aprovar
          </p>
        </div>
        <Botao variante="fantasma" className="shrink-0 px-3 text-xs" carregando={carregando} onClick={cancelar}>
          Cancelar
        </Botao>
      </div>
      {erro && <Aviso tom="erro" className="mt-3">{erro.message}</Aviso>}
    </Cartao>
  );
}
