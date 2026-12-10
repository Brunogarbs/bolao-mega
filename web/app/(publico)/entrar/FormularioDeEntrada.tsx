"use client";

import Link from "next/link";
import { useSearchParams } from "next/navigation";
import { useState } from "react";
import { api, entrar } from "@/lib/api";
import { codigoDoConvite } from "@/lib/convite";
import { useEnvio } from "@/lib/useEnvio";
import { CampoDeSenha } from "@/components/CampoDeSenha";
import { Formulario } from "@/components/Formulario";
import { Aviso, Botao, Campo } from "@/components/ui";

/** Só aceita voltar para caminhos do próprio site. */
function destinoSeguro(voltar: string | null) {
  return voltar && voltar.startsWith("/") && !voltar.startsWith("//") ? voltar : "/";
}

export function FormularioDeEntrada() {
  const parametros = useSearchParams();
  const voltar = destinoSeguro(parametros.get("voltar"));
  const [login, setLogin] = useState("");
  const [senha, setSenha] = useState("");
  const { carregando, erro, mensagem, setMensagem, enviar } = useEnvio();
  const naoConfirmado = erro?.codigo === "email_nao_confirmado";

  async function aoEnviar(e: React.FormEvent) {
    e.preventDefault();
    const ok = await enviar(async () => {
      await entrar(login, senha);
      return true;
    });
    // Navegação completa: o proxy passa a ver o cookie da sessão.
    if (ok) window.location.assign(voltar);
  }

  async function reenviarConfirmacao() {
    if (!login.includes("@")) {
      setMensagem("Digite seu e-mail no campo acima para reenviar a confirmação.");
      return;
    }
    await enviar(() => api("auth/resend-confirmation", "POST", { email: login, convite: codigoDoConvite(voltar) }));
    setMensagem("Se o e-mail estiver cadastrado, enviamos um novo link de confirmação.");
  }

  return (
    <Formulario erro={erro} onSubmit={aoEnviar} className="flex flex-col gap-4">
      <h1 className="text-lg font-semibold">Entrar</h1>
      {parametros.get("confirmado") && <Aviso tom="sucesso">E-mail confirmado! Agora é só entrar.</Aviso>}
      {parametros.get("redefinida") && <Aviso tom="sucesso">Senha alterada. Entre com a nova senha.</Aviso>}
      {erro && (
        <Aviso tom="erro">
          {erro.message}
          {naoConfirmado && (
            <button type="button" onClick={reenviarConfirmacao} className="block min-h-11 text-left font-semibold underline">
              Reenviar e-mail de confirmação
            </button>
          )}
        </Aviso>
      )}
      {mensagem && <Aviso tom="info">{mensagem}</Aviso>}
      <Campo
        id="login"
        rotulo="Usuário ou e-mail"
        autoComplete="username"
        autoCapitalize="none"
        required
        value={login}
        onChange={(e) => setLogin(e.target.value)}
        erro={erro?.campo("login")}
      />
      <CampoDeSenha
        id="senha"
        rotulo="Senha"
        autoComplete="current-password"
        required
        value={senha}
        onChange={(e) => setSenha(e.target.value)}
        erro={erro?.campo("senha")}
      />
      <Botao type="submit" carregando={carregando}>
        Entrar
      </Botao>
      <div className="-my-3 flex justify-between text-sm">
        <Link href="/esqueci-senha" className="inline-flex min-h-11 items-center text-suave hover:text-texto">
          Esqueci a senha
        </Link>
        <Link href={voltar === "/" ? "/cadastro" : `/cadastro?voltar=${encodeURIComponent(voltar)}`} className="inline-flex min-h-11 items-center font-semibold text-marca-700 dark:text-marca-200">
          Criar conta
        </Link>
      </div>
    </Formulario>
  );
}
