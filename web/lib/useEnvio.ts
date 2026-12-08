"use client";

import { useState } from "react";
import { ErroDaApi, mensagemDe } from "./erros";

/** Estado de um envio de formulário: carregando, erro (com campos) e a função que envia. */
export function useEnvio() {
  const [carregando, setCarregando] = useState(false);
  const [erro, setErro] = useState<ErroDaApi | null>(null);
  const [mensagem, setMensagem] = useState<string | null>(null);

  async function enviar<T>(acao: () => Promise<T>): Promise<T | undefined> {
    setCarregando(true);
    setErro(null);
    setMensagem(null);
    try {
      return await acao();
    } catch (e) {
      if (e instanceof ErroDaApi) setErro(e);
      else setErro(new ErroDaApi(0, undefined, mensagemDe(e)));
      return undefined;
    } finally {
      setCarregando(false);
    }
  }

  return { carregando, erro, mensagem, setMensagem, enviar, limparErro: () => setErro(null) };
}
