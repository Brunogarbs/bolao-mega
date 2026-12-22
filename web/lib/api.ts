"use client";

import useSWR, { type SWRConfiguration } from "swr";
import { comEspera } from "./espera";
import { ErroDaApi, erroDaResposta, semConexao } from "./erros";

type Metodo = "GET" | "POST" | "PUT" | "PATCH" | "DELETE";

/** Faz o pedido e lê o corpo. Falha de rede vira mensagem em português; corpo que não é JSON (página de erro) é ignorado. */
async function chamar(endereco: string, opcoes: RequestInit) {
  let resposta: Response;
  let texto: string;
  try {
    resposta = await comEspera(fetch(endereco, opcoes));
    texto = await resposta.text();
  } catch {
    throw semConexao();
  }
  let json: unknown;
  try {
    json = texto ? JSON.parse(texto) : undefined;
  } catch {
    // Resposta boa que não dá para ler não pode passar por "sem dados".
    if (resposta.ok) throw erroDaResposta(502, undefined);
  }
  return { resposta, json };
}

/**
 * Chama a Api pelo proxy do próprio site (/api/...). Lança ErroDaApi em respostas de erro.
 * Em 401 (sessão ausente ou expirada) volta para o login guardando a página atual.
 */
export async function api<T = unknown>(caminho: string, metodo: Metodo = "GET", corpo?: unknown): Promise<T> {
  // FormData (arquivo) vai como está: o navegador põe o content-type com o boundary.
  const ehJson = corpo !== undefined && !(corpo instanceof FormData);
  const { resposta, json } = await chamar(`/api/${caminho.replace(/^\//, "")}`, {
    method: metodo,
    headers: ehJson ? { "content-type": "application/json" } : undefined,
    body: ehJson ? JSON.stringify(corpo) : (corpo as FormData | undefined),
  });

  if (resposta.status === 401 && !caminho.startsWith("auth/")) {
    irParaLogin();
    throw new ErroDaApi(401, "sessao_expirada", "Sua sessão expirou. Entre de novo.");
  }
  if (!resposta.ok) throw erroDaResposta(resposta.status, json);
  return json as T;
}

/** Baixa um arquivo (o bilhete, por exemplo) com os mesmos erros de `api`. */
export async function baixar(caminho: string): Promise<Blob> {
  let resposta: Response;
  try {
    resposta = await comEspera(fetch(`/api/${caminho}`));
    if (resposta.ok) return await resposta.blob();
  } catch {
    throw semConexao();
  }
  if (resposta.status === 401) {
    irParaLogin();
    throw new ErroDaApi(401, "sessao_expirada", "Sua sessão expirou. Entre de novo.");
  }
  throw erroDaResposta(resposta.status, await resposta.json().catch(() => undefined));
}

function irParaLogin() {
  const voltar = window.location.pathname + window.location.search;
  // Navegação completa de propósito: descarta o cache do SWR da sessão anterior.
  // eslint-disable-next-line @next/next/no-location-assign-relative-destination
  window.location.assign(`/entrar?voltar=${encodeURIComponent(voltar)}`);
}

/** Leitura com cache (SWR). Passe null para não buscar. */
export function useApi<T>(caminho: string | null, opcoes?: SWRConfiguration<T, ErroDaApi>) {
  return useSWR<T, ErroDaApi>(caminho, (c: string) => api<T>(c), opcoes);
}

/**
 * Leitura em que "ainda não existe" é uma resposta normal: o erro com esse `codigo` vira `null`. Assim a tela sem dados
 * também continua no lugar se a rede cair (`undefined` = carregando).
 */
export function useApiOuNada<T>(caminho: string, codigo: string) {
  return useSWR<T | null, ErroDaApi>(caminho, (c: string) =>
    api<T>(c).catch((e) => {
      if (e instanceof ErroDaApi && e.codigo === codigo) return null;
      throw e;
    }),
  );
}

export async function entrar(login: string, senha: string) {
  const { resposta, json } = await chamar("/api/sessao", {
    method: "POST",
    headers: { "content-type": "application/json" },
    body: JSON.stringify({ login, senha }),
  });
  if (!resposta.ok) throw erroDaResposta(resposta.status, json);
}

export async function sair() {
  await fetch("/api/sessao", { method: "DELETE" });
  // Navegação completa de propósito: descarta o cache do SWR da sessão encerrada.
  // eslint-disable-next-line @next/next/no-location-assign-relative-destination
  window.location.assign("/entrar");
}
