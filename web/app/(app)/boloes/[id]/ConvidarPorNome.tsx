"use client";

import { useState } from "react";
import { api } from "@/lib/api";
import { useEnvio } from "@/lib/useEnvio";
import { Formulario } from "@/components/Formulario";
import { Aviso, Botao, Campo } from "@/components/ui";

/** Convite direto: vai por e-mail e, para quem já tem conta, aparece também na tela inicial. */
export function ConvidarPorNome({ bolaoId }: { bolaoId: string }) {
  const [destinatario, setDestinatario] = useState("");
  const { carregando, erro, mensagem, setMensagem, enviar } = useEnvio();

  async function convidar(e: React.FormEvent) {
    e.preventDefault();
    const para = destinatario.trim();
    const ok = await enviar(async () => {
      await api(`pools/${bolaoId}/invites/email`, "POST", { destinatario: para });
      return true;
    });
    if (!ok) return;
    // Pelo e-mail a Api não diz se a pessoa já está no bolão, para não revelar de quem é o endereço.
    setMensagem(para.replace(/^@/, "").includes("@") ? `Convite enviado para ${para}. Se a pessoa já estiver no bolão, nada é enviado.` : `Convite enviado para ${para}.`);
    setDestinatario("");
  }

  return (
    <Formulario erro={erro} onSubmit={convidar} className="flex flex-col gap-3">
      {erro && !erro.campo("destinatario") && <Aviso tom="erro">{erro.message}</Aviso>}
      {mensagem && <Aviso tom="sucesso">{mensagem}</Aviso>}
      <Campo
        id="destinatario"
        rotulo="Usuário ou e-mail"
        autoCapitalize="none"
        autoCorrect="off"
        autoComplete="off"
        spellCheck={false}
        inputMode="email"
        maxLength={254}
        value={destinatario}
        onChange={(e) => setDestinatario(e.target.value)}
        erro={erro?.campo("destinatario")}
        ajuda="O convite chega por e-mail e vale por 7 dias."
      />
      <Botao type="submit" carregando={carregando} disabled={destinatario.trim().length === 0}>
        Enviar convite
      </Botao>
    </Formulario>
  );
}
