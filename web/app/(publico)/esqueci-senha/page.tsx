"use client";

import Link from "next/link";
import { useState } from "react";
import { api } from "@/lib/api";
import { useEnvio } from "@/lib/useEnvio";
import { Formulario } from "@/components/Formulario";
import { Aviso, Botao, Campo } from "@/components/ui";

export default function PaginaEsqueciSenha() {
  const [email, setEmail] = useState("");
  const [enviado, setEnviado] = useState(false);
  const { carregando, erro, enviar } = useEnvio();

  async function aoEnviar(e: React.FormEvent) {
    e.preventDefault();
    const ok = await enviar(async () => {
      await api("auth/forgot-password", "POST", { email });
      return true;
    });
    if (ok) setEnviado(true);
  }

  return (
    <Formulario erro={erro} onSubmit={aoEnviar} className="flex flex-col gap-4">
      <h1 className="text-lg font-semibold">Esqueci a senha</h1>
      {enviado ? (
        <Aviso tom="sucesso">Se houver uma conta com esse e-mail, enviamos um link para criar uma nova senha.</Aviso>
      ) : (
        <>
          <p className="text-sm text-suave">Informe o e-mail da sua conta. Vamos mandar um link para você criar uma nova senha.</p>
          {erro && <Aviso tom="erro">{erro.message}</Aviso>}
          <Campo id="email" rotulo="E-mail" type="email" autoComplete="email" required value={email} onChange={(e) => setEmail(e.target.value)} />
          <Botao type="submit" carregando={carregando}>
            Enviar link
          </Botao>
        </>
      )}
      <Link href="/entrar" className="-my-3 flex min-h-11 items-center justify-center text-sm text-suave hover:text-texto">
        Voltar para o login
      </Link>
    </Formulario>
  );
}
