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
    const aceito = await enviar(() => api<{ bolaoId: string; nome: string }>(`invites/${encodeURIComponent(codigo)}/accept`, "POST"));
    if (aceito) router.replace(`/boloes/${aceito.bolaoId}`);
  }

  return (
    <Cartao className="mt-6 flex flex-col gap-4 text-center">
      <h1 className="text-lg font-semibold">Você foi convidado para um bolão</h1>
      <p className="text-sm text-suave">Ao entrar, você já participa: cadastra seus jogos e acompanha os de todo mundo.</p>
      {erro && <Aviso tom="erro">{erro.message}</Aviso>}
      {erro?.codigo === "convite_invalido" ? (
        <LinkBotao href="/" variante="secundario">
          Ir para meus bolões
        </LinkBotao>
      ) : (
        <Botao onClick={aceitar} carregando={carregando}>
          Entrar no bolão
        </Botao>
      )}
    </Cartao>
  );
}
