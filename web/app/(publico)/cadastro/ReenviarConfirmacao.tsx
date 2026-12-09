"use client";

import { useEffect, useState } from "react";
import { api } from "@/lib/api";
import { useEnvio } from "@/lib/useEnvio";
import { Aviso, Botao } from "@/components/ui";

/** A Api manda no máximo um e-mail por minuto para cada conta. */
const INTERVALO = 60;

/** Aparece logo depois do cadastro, então já começa contando: o primeiro e-mail acabou de sair. */
export function ReenviarConfirmacao({ email, convite }: { email: string; convite?: string }) {
  const [falta, setFalta] = useState(INTERVALO);
  const { carregando, erro, mensagem, setMensagem, enviar } = useEnvio();

  useEffect(() => {
    if (falta === 0) return;
    const espera = setTimeout(() => setFalta(falta - 1), 1000);
    return () => clearTimeout(espera);
  }, [falta]);

  async function reenviar() {
    const ok = await enviar(async () => {
      await api("auth/resend-confirmation", "POST", { email, convite });
      return true;
    });
    if (!ok) return;
    setFalta(INTERVALO);
    setMensagem("Enviamos um novo link.");
  }

  return (
    <div className="flex flex-col gap-3">
      <p className="text-sm text-suave">Não chegou? Olhe também no spam e na aba Promoções.</p>
      {erro && <Aviso tom="erro">{erro.message}</Aviso>}
      {mensagem && <Aviso tom="sucesso">{mensagem}</Aviso>}
      <Botao variante="secundario" disabled={falta > 0} carregando={carregando} onClick={reenviar}>
        {falta > 0 ? `Reenviar em ${falta}s` : "Reenviar e-mail"}
      </Botao>
    </div>
  );
}
