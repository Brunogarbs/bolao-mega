"use client";

import useSWR, { type SWRConfiguration } from "swr";
import { comEspera } from "./espera";
import { ErroDaApi, erroDaResposta } from "./erros";

type Metodo = "GET" | "POST" | "PUT" | "PATCH" | "DELETE";

/**
 * Chama a Api pelo proxy do próprio site (/api/...). Lança ErroDaApi em respostas de erro.
 * Em 401 (sessão ausente ou expirada) volta para o login guardando a página atual.
 */
export async function api<T = unknown>(caminho: string, metodo: Metodo = "GET", corpo?: unknown): Promise<T> {
  // FormData (arquivo) vai como está: o navegador põe o content-type com o boundary.
  const ehJson = corpo !== undefined && !(corpo instanceof FormData);
  const resposta = await comEspera(
    fetch(`/api/${caminho.replace(/^\//, "")}`, {
      method: metodo,
      headers: ehJson ? { "content-type": "application/json" } : undefined,
      body: ehJson ? JSON.stringify(corpo) : (corpo as FormData | undefined),
    }),
  );

  const texto = await resposta.text();
  const json: unknown = texto ? JSON.parse(texto) : undefined;

  if (resposta.status === 401 && !caminho.startsWith("auth/")) {
    irParaLogin();
    throw new ErroDaApi(401, "sessao_expirada", "Sua sessão expirou. Entre de novo.");
  }
  if (!resposta.ok) throw erroDaResposta(resposta.status, json);
  return json as T;
}

export function irParaLogin() {
  const voltar = window.location.pathname + window.location.search;
  // Navegação completa de propósito: descarta o cache do SWR da sessão anterior.
  // eslint-disable-next-line @next/next/no-location-assign-relative-destination
  window.location.assign(`/entrar?voltar=${encodeURIComponent(voltar)}`);
}

/** Leitura com cache (SWR). Passe null para não buscar. */
export function useApi<T>(caminho: string | null, opcoes?: SWRConfiguration<T, ErroDaApi>) {
  return useSWR<T, ErroDaApi>(caminho, (c: string) => api<T>(c), opcoes);
}

export async function entrar(login: string, senha: string) {
  const resposta = await comEspera(
    fetch("/api/sessao", {
      method: "POST",
      headers: { "content-type": "application/json" },
      body: JSON.stringify({ login, senha }),
    }),
  );
  const texto = await resposta.text();
  if (!resposta.ok) throw erroDaResposta(resposta.status, texto ? JSON.parse(texto) : undefined);
}

export async function sair() {
  await fetch("/api/sessao", { method: "DELETE" });
  // Navegação completa de propósito: descarta o cache do SWR da sessão encerrada.
  // eslint-disable-next-line @next/next/no-location-assign-relative-destination
  window.location.assign("/entrar");
}
