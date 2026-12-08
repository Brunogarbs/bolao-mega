"use client";

import { useParams, useRouter } from "next/navigation";
import { api } from "@/lib/api";
import { useEnvio } from "@/lib/useEnvio";
import { Aviso, Botao, Cartao, LinkBotao } from "@/components/ui";

export function AceitarConvite() {
  const { codigo } = useParams<{ codigo: string }>();
  const router = useRouter();
  const { carregando, erro, enviar } = useEnvio();

  async function aceitar() {
    const grupo = await enviar(() => api<{ grupoId: string; nome: string }>(`invites/${encodeURIComponent(codigo)}/accept`, "POST"));
    if (grupo) router.replace(`/grupos/${grupo.grupoId}`);
  }

  return (
    <Cartao className="mt-6 flex flex-col gap-4 text-center">
      <h1 className="text-lg font-semibold">Você foi convidado para um grupo</h1>
      <p className="text-sm text-suave">Ao entrar, você vê os bolões do grupo e pode participar deles.</p>
      {erro && <Aviso tom="erro">{erro.message}</Aviso>}
      {erro?.codigo === "convite_invalido" ? (
        <LinkBotao href="/" variante="secundario">
          Ir para meus grupos
        </LinkBotao>
      ) : (
        <Botao onClick={aceitar} carregando={carregando}>
          Entrar no grupo
        </Botao>
      )}
    </Cartao>
  );
}
