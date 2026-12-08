"use client";

import Link from "next/link";
import { useRouter, useSearchParams } from "next/navigation";
import { useState } from "react";
import { api } from "@/lib/api";
import { useEnvio } from "@/lib/useEnvio";
import { Aviso, Botao, Campo } from "@/components/ui";

export function FormularioDeNovaSenha() {
  const router = useRouter();
  const parametros = useSearchParams();
  const usuarioId = parametros.get("usuarioId");
  const token = parametros.get("token");
  const [novaSenha, setNovaSenha] = useState("");
  const { carregando, erro, enviar } = useEnvio();

  if (!usuarioId || !token)
    return (
      <div className="flex flex-col gap-4">
        <Aviso tom="erro">Link incompleto. Peça um novo em “Esqueci a senha”.</Aviso>
        <Link href="/esqueci-senha" className="text-sm font-semibold text-marca-700 dark:text-marca-200">
          Esqueci a senha
        </Link>
      </div>
    );

  async function aoEnviar(e: React.FormEvent) {
    e.preventDefault();
    const ok = await enviar(async () => {
      await api("auth/reset-password", "POST", { usuarioId, token, novaSenha });
      return true;
    });
    if (ok) router.replace("/entrar?redefinida=1");
  }

  const erroDoCampo = erro?.campo("novaSenha") ?? erro?.campo("senha");
  return (
    <form onSubmit={aoEnviar} className="flex flex-col gap-4" noValidate>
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
      <Campo
        id="novaSenha"
        rotulo="Nova senha"
        type="password"
        autoComplete="new-password"
        required
        value={novaSenha}
        onChange={(e) => setNovaSenha(e.target.value)}
        erro={erroDoCampo}
        ajuda="Mínimo de 8 caracteres, com letra minúscula e número."
      />
      <Botao type="submit" carregando={carregando}>
        Salvar nova senha
      </Botao>
    </form>
  );
}
