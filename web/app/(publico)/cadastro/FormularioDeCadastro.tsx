"use client";

import Link from "next/link";
import { useSearchParams } from "next/navigation";
import { useState } from "react";
import { api } from "@/lib/api";
import { codigoDoConvite } from "@/lib/convite";
import { useEnvio } from "@/lib/useEnvio";
import { CamposDeSenha, SENHA_VAZIA, senhasConferem } from "@/components/CamposDeSenha";
import { Formulario } from "@/components/Formulario";
import { Aviso, Botao, Campo } from "@/components/ui";
import { ReenviarConfirmacao } from "./ReenviarConfirmacao";

export function FormularioDeCadastro() {
  // Quem chegou por um convite volta para ele depois de confirmar o e-mail, mesmo em outro aparelho.
  const convite = codigoDoConvite(useSearchParams().get("voltar"));
  const entrar = convite ? `/entrar?voltar=${encodeURIComponent(`/convite/${convite}`)}` : "/entrar";
  const [dados, setDados] = useState({ nome: "", usuario: "", email: "" });
  const [senha, setSenha] = useState(SENHA_VAZIA);
  const [tentouEnviar, setTentouEnviar] = useState(false);
  const [cadastrado, setCadastrado] = useState(false);
  const { carregando, erro, enviar } = useEnvio();
  const mudar = (campo: keyof typeof dados) => (e: React.ChangeEvent<HTMLInputElement>) => setDados({ ...dados, [campo]: e.target.value });

  async function aoEnviar(e: React.FormEvent) {
    e.preventDefault();
    setTentouEnviar(true);
    if (!senhasConferem(senha)) return;
    const ok = await enviar(async () => {
      await api("auth/register", "POST", { ...dados, senha: senha.senha, convite });
      return true;
    });
    if (ok) setCadastrado(true);
  }

  if (cadastrado)
    return (
      <div className="flex flex-col gap-4">
        <h1 className="text-lg font-semibold">Confira seu e-mail</h1>
        <p className="text-sm text-suave">
          Enviamos um link de confirmação para <strong className="text-texto">{dados.email}</strong>. Abra o link e digite sua senha para entrar.
        </p>
        <ReenviarConfirmacao email={dados.email} convite={convite} />
        <Link href={entrar} className="inline-flex min-h-11 items-center text-sm font-semibold text-marca-700 dark:text-marca-200">
          Ir para o login
        </Link>
      </div>
    );

  return (
    <Formulario erro={erro} onSubmit={aoEnviar} className="flex flex-col gap-4">
      <h1 className="text-lg font-semibold">Criar conta</h1>
      {convite && <Aviso tom="info">Você recebeu um convite! Crie sua conta e depois é só entrar no bolão.</Aviso>}
      {erro && Object.keys(erro.campos).length === 0 && <Aviso tom="erro">{erro.message}</Aviso>}
      {erro?.campo("geral") && <Aviso tom="erro">{erro.campo("geral")}</Aviso>}
      <Campo id="nome" rotulo="Nome" autoComplete="name" required value={dados.nome} onChange={mudar("nome")} erro={erro?.campo("nome")} />
      <Campo
        id="usuario"
        rotulo="Usuário"
        autoComplete="username"
        autoCapitalize="none"
        required
        value={dados.usuario}
        onChange={mudar("usuario")}
        erro={erro?.campo("usuario")}
        ajuda="Como seus amigos vão te encontrar."
      />
      <Campo id="email" rotulo="E-mail" type="email" autoComplete="email" required value={dados.email} onChange={mudar("email")} erro={erro?.campo("email")} />
      <CamposDeSenha rotulo="Senha" valor={senha} aoMudar={setSenha} erro={erro?.campo("senha")} tentouEnviar={tentouEnviar} />
      <Botao type="submit" carregando={carregando}>
        Criar conta
      </Botao>
      <p className="text-center text-xs text-suave">
        Ao criar a conta, você concorda com o uso dos seus dados descrito em{" "}
        <Link href="/privacidade" className="font-semibold underline">
          Privacidade
        </Link>
        .
      </p>
      <p className="-my-3 text-center text-sm text-suave">
        Já tem conta?{" "}
        <Link href={entrar} className="inline-flex min-h-11 items-center px-2 font-semibold text-marca-700 dark:text-marca-200">
          Entrar
        </Link>
      </p>
    </Formulario>
  );
}
