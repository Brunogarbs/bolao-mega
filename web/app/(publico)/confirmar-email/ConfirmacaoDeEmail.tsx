"use client";

import Link from "next/link";
import { useSearchParams } from "next/navigation";
import { useState } from "react";
import { api, entrar } from "@/lib/api";
import { codigoDoConvite } from "@/lib/convite";
import { useEnvio } from "@/lib/useEnvio";
import { CampoDeSenha } from "@/components/CampoDeSenha";
import { Formulario } from "@/components/Formulario";
import { Aviso, Botao } from "@/components/ui";

/** Pede a senha para só quem criou a conta poder ativá-la; com ela, já entra. */
export function ConfirmacaoDeEmail() {
  const parametros = useSearchParams();
  const usuarioId = parametros.get("usuarioId");
  const token = parametros.get("token");
  const convite = codigoDoConvite(`/convite/${parametros.get("convite") ?? ""}`);
  const [senha, setSenha] = useState("");
  const { carregando, erro, enviar } = useEnvio();

  if (!usuarioId || !token || erro?.codigo === "token_invalido")
    return (
      <div className="flex flex-col gap-4">
        <h1 className="text-lg font-semibold">Confirmar e-mail</h1>
        <Aviso tom="erro">{erro?.message ?? "Link de confirmação incompleto."}</Aviso>
        <p className="text-sm text-suave">Entre com seu usuário e senha. Se o e-mail ainda não estiver confirmado, dá para pedir outro link lá.</p>
        <Link href="/entrar" className="inline-flex min-h-11 items-center text-sm font-semibold text-marca-700 dark:text-marca-200">
          Ir para o login
        </Link>
      </div>
    );

  async function aoEnviar(e: React.FormEvent) {
    e.preventDefault();
    const seguir = await enviar(async () => {
      const { usuario, bolaoId } = await api<{ usuario: string; bolaoId: string | null }>("auth/confirm-email", "POST", { usuarioId, token, senha, convite });
      // Com o convite valendo, a Api já pôs a pessoa no bolão; vencido, a tela do convite explica.
      const destino = bolaoId ? `/boloes/${bolaoId}` : convite ? `/convite/${convite}` : "/";
      // Confirmado: se a entrada falhar, é só entrar pelo login.
      return entrar(usuario, senha).then(
        () => destino,
        () => `/entrar?confirmado=1&voltar=${encodeURIComponent(destino)}`,
      );
    });
    // Navegação completa: o proxy passa a ver o cookie da sessão.
    if (seguir) window.location.assign(seguir);
  }

  const erroDaSenha = erro?.campo("senha");
  return (
    <Formulario erro={erro} onSubmit={aoEnviar} className="flex flex-col gap-4">
      <h1 className="text-lg font-semibold">Confirmar e-mail</h1>
      <p className="text-sm text-suave">Para ativar a conta, digite a senha que você criou no cadastro.</p>
      {erro && !erroDaSenha && <Aviso tom="erro">{erro.message}</Aviso>}
      <CampoDeSenha id="senha" rotulo="Senha" autoComplete="current-password" required value={senha} onChange={(e) => setSenha(e.target.value)} erro={erroDaSenha} />
      <Botao type="submit" carregando={carregando}>
        Confirmar e entrar
      </Botao>
      <Link href="/esqueci-senha" className="-my-3 flex min-h-11 items-center justify-center text-sm text-suave hover:text-texto">
        Esqueci a senha
      </Link>
      <p className="text-center text-xs text-suave">Não foi você quem criou esta conta? Feche esta página: sem a senha, ela não é ativada.</p>
    </Formulario>
  );
}
