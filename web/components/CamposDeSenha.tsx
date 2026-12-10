"use client";

import { useState } from "react";
import { CampoDeSenha } from "./CampoDeSenha";

/** Senha nova e a repetição. Quem envia só segue se `senhasConferem`, para ninguém se trancar por erro de digitação. */
export interface SenhaNova {
  senha: string;
  repetida: string;
}

export const SENHA_VAZIA: SenhaNova = { senha: "", repetida: "" };

export const senhasConferem = ({ senha, repetida }: SenhaNova) => senha === repetida;

export function CamposDeSenha({
  rotulo,
  valor,
  aoMudar,
  erro,
  tentouEnviar,
}: {
  rotulo: string;
  valor: SenhaNova;
  aoMudar: (valor: SenhaNova) => void;
  erro?: string;
  tentouEnviar: boolean;
}) {
  // Só acusa depois de sair do campo ou tentar enviar, não a cada tecla.
  const [saiu, setSaiu] = useState(false);
  const diferentes = !senhasConferem(valor) && (tentouEnviar || (saiu && valor.repetida !== ""));

  return (
    <>
      <CampoDeSenha
        id="senha"
        rotulo={rotulo}
        autoComplete="new-password"
        required
        value={valor.senha}
        onChange={(e) => aoMudar({ ...valor, senha: e.target.value })}
        erro={erro}
        ajuda="Mínimo de 8 caracteres, com letra minúscula e número."
      />
      <CampoDeSenha
        id="senhaRepetida"
        rotulo="Repita a senha"
        autoComplete="new-password"
        required
        value={valor.repetida}
        onChange={(e) => aoMudar({ ...valor, repetida: e.target.value })}
        onBlur={() => setSaiu(true)}
        erro={diferentes ? "As senhas não são iguais." : undefined}
      />
    </>
  );
}
