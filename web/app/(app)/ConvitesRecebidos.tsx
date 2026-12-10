"use client";

import { useRouter } from "next/navigation";
import { useSWRConfig } from "swr";
import { api, useApi } from "@/lib/api";
import { formatarMoeda, NOMES_DAS_LOTERIAS } from "@/lib/formatos";
import type { ConviteRecebido } from "@/lib/tipos";
import { useEnvio } from "@/lib/useEnvio";
import { Aviso, Botao, Cartao } from "@/components/ui";

/** Convites esperando resposta. Sem convites, ou se falhar, não mostra nada: a lista de bolões é o principal. */
export function ConvitesRecebidos() {
  const { data: convites } = useApi<ConviteRecebido[]>("me/invites");
  if (!convites?.length) return null;
  return (
    <section aria-label="Convites recebidos" className="flex flex-col gap-3">
      {convites.map((c) => (
        <ConviteParaMim key={c.bolaoId} convite={c} />
      ))}
    </section>
  );
}

function ConviteParaMim({ convite: c }: { convite: ConviteRecebido }) {
  const router = useRouter();
  const { mutate } = useSWRConfig();
  const entrada = useEnvio();
  const recusa = useEnvio();
  const erro = entrada.erro ?? recusa.erro;

  async function entrar() {
    const ok = await entrada.enviar(async () => {
      await api(`invites/${encodeURIComponent(c.codigo)}/accept`, "POST");
      return true;
    });
    if (!ok) return;
    router.push(`/boloes/${c.bolaoId}`);
    await Promise.all([mutate("me/invites"), mutate("pools")]);
  }

  async function recusar() {
    await recusa.enviar(() => api(`me/invites/${c.bolaoId}`, "DELETE"));
    await mutate("me/invites");
  }

  return (
    <Cartao className="border-ouro-400">
      <p className="text-sm text-suave">
        <strong className="text-texto">{c.convidadoPor}</strong> convidou você para
      </p>
      <p className="line-clamp-2 break-words font-display text-lg font-bold">{c.bolao}</p>
      <p className="text-sm text-suave">
        {NOMES_DAS_LOTERIAS[c.loteria]} · concurso {c.concurso} · {formatarMoeda(c.valorPorPessoa)} por pessoa
      </p>
      {erro && <Aviso tom="erro" className="mt-3">{erro.message}</Aviso>}
      <div className="mt-3 flex gap-2">
        <Botao variante="secundario" className="flex-1" carregando={recusa.carregando} disabled={entrada.carregando} onClick={recusar}>
          Recusar
        </Botao>
        <Botao className="flex-1" carregando={entrada.carregando} disabled={recusa.carregando} onClick={entrar}>
          Entrar no bolão
        </Botao>
      </div>
    </Cartao>
  );
}
