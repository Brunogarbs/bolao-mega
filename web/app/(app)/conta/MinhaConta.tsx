"use client";

import Link from "next/link";
import { useState } from "react";
import { api, sair, useApi } from "@/lib/api";
import { erroQueImpede } from "@/lib/erros";
import type { Usuario } from "@/lib/tipos";
import { useEnvio } from "@/lib/useEnvio";
import { Voltar } from "@/components/Cabecalho";
import { ErroAoCarregar } from "@/components/Erro";
import { CampoDeSenha } from "@/components/CampoDeSenha";
import { Formulario } from "@/components/Formulario";
import { Aviso, Botao, Carregando, Cartao, Linha, TituloDoCartao } from "@/components/ui";

export function MinhaConta() {
  const { data: eu, error, mutate } = useApi<Usuario>("me");
  const erro = erroQueImpede(error, eu);
  if (erro) return <ErroAoCarregar erro={erro} tentarDeNovo={() => mutate()} />;
  if (!eu) return <Carregando />;
  return (
    <div className="flex flex-col gap-4">
      <div>
        <Voltar href="/">Meus bolões</Voltar>
        <h1 className="text-2xl font-extrabold">Minha conta</h1>
      </div>
      <Cartao>
        <dl className="divide-y divide-borda">
          <Linha rotulo="Nome">{eu.nome}</Linha>
          <Linha rotulo="Usuário">@{eu.usuario}</Linha>
          <Linha rotulo="E-mail">
            <span className="break-all">{eu.email}</span>
          </Linha>
        </dl>
        <Link href="/privacidade" className="mt-2 -mb-2 inline-flex min-h-11 items-center text-sm font-semibold text-marca-700 dark:text-marca-300">
          Como cuidamos dos seus dados
        </Link>
      </Cartao>
      <ExcluirConta />
    </div>
  );
}

function ExcluirConta() {
  const [confirmando, setConfirmando] = useState(false);
  const [senha, setSenha] = useState("");
  const { carregando, erro, enviar } = useEnvio();

  async function excluir(e: React.FormEvent) {
    e.preventDefault();
    const ok = await enviar(async () => {
      await api("me/delete", "POST", { senha });
      return true;
    });
    if (ok) await sair();
  }

  return (
    <Cartao indice={1}>
      <TituloDoCartao>Excluir conta</TituloDoCartao>
      <p className="text-sm text-suave">
        Seu nome, usuário e e-mail são apagados e você não consegue mais entrar. Seus jogos em bolões de outras pessoas continuam lá como “Conta
        excluída”, porque fazem parte da aposta do grupo. Não dá para desfazer.
      </p>
      {confirmando ? (
        <Formulario erro={erro} onSubmit={excluir} className="mt-4 flex flex-col gap-3">
          {erro && !erro.campo("senha") && <Aviso tom="erro">{erro.message}</Aviso>}
          <CampoDeSenha
            id="senha"
            rotulo="Digite sua senha para confirmar"
            autoComplete="current-password"
            autoFocus
            value={senha}
            onChange={(e) => setSenha(e.target.value)}
            erro={erro?.campo("senha")}
          />
          <div className="flex gap-2">
            <Botao variante="secundario" className="flex-1" disabled={carregando} onClick={() => (setConfirmando(false), setSenha(""))}>
              Manter conta
            </Botao>
            <Botao type="submit" variante="perigo" className="flex-1" carregando={carregando} disabled={senha.length === 0}>
              Excluir conta
            </Botao>
          </div>
        </Formulario>
      ) : (
        <Botao variante="fantasma" className="mt-2 px-0 text-red-700 hover:bg-transparent hover:underline dark:text-red-300 dark:hover:bg-transparent" onClick={() => setConfirmando(true)}>
          Quero excluir minha conta
        </Botao>
      )}
    </Cartao>
  );
}
