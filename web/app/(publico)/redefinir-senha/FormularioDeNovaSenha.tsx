"use client";

import Link from "next/link";
import { useRouter, useSearchParams } from "next/navigation";
import { useState } from "react";
import { api } from "@/lib/api";
import { useEnvio } from "@/lib/useEnvio";
import { CamposDeSenha, SENHA_VAZIA, senhasConferem } from "@/components/CamposDeSenha";
import { Formulario } from "@/components/Formulario";
import { Aviso, Botao } from "@/components/ui";

export function FormularioDeNovaSenha() {
  const router = useRouter();
  const parametros = useSearchParams();
  const usuarioId = parametros.get("usuarioId");
  const token = parametros.get("token");
  const [senha, setSenha] = useState(SENHA_VAZIA);
  const [tentouEnviar, setTentouEnviar] = useState(false);
  const { carregando, erro, enviar } = useEnvio();

  if (!usuarioId || !token)
    return (
      <div className="flex flex-col gap-4">
        <Aviso tom="erro">Link incompleto. Peça um novo em “Esqueci a senha”.</Aviso>
        <Link href="/esqueci-senha" className="inline-flex min-h-11 items-center text-sm font-semibold text-marca-700 dark:text-marca-200">
          Esqueci a senha
        </Link>
      </div>
    );

  async function aoEnviar(e: React.FormEvent) {
    e.preventDefault();
    setTentouEnviar(true);
    if (!senhasConferem(senha)) return;
    const ok = await enviar(async () => {
      await api("auth/reset-password", "POST", { usuarioId, token, novaSenha: senha.senha });
      return true;
    });
    if (ok) router.replace("/entrar?redefinida=1");
  }

  const erroDoCampo = erro?.campo("novaSenha") ?? erro?.campo("senha");
  return (
    <Formulario erro={erro} onSubmit={aoEnviar} className="flex flex-col gap-4">
      <h1 className="text-lg font-semibold">Criar nova senha</h1>
      {erro && !erroDoCampo && (
        <Aviso tom="erro">
          {erro.message}{" "}
          {erro.codigo === "token_invalido" && (
            <Link href="/esqueci-senha" className="font-semibold underline">
              Pedir novo link
            </Link>
          )}
        </Aviso>
      )}
      <CamposDeSenha rotulo="Nova senha" valor={senha} aoMudar={setSenha} erro={erroDoCampo} tentouEnviar={tentouEnviar} />
      <Botao type="submit" carregando={carregando}>
        Salvar nova senha
      </Botao>
    </Formulario>
  );
}
