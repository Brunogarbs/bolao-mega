import type { JogoDaPlanilha, PreviaDaPlanilha } from "./tipos";

/** Nome na planilha → participação que recebe os jogos ("" = não importar). */
export type Donos = Record<string, string>;

/** Linhas sem nome usam a chave vazia. */
export const chaveDaPessoa = (nome: string | null) => nome ?? "";

/** Sugestão da Api para cada nome; se a planilha não tem nomes, os jogos são de quem está importando. */
export function donosIniciais(previa: PreviaDaPlanilha, minhaParticipacaoId: string | null): Donos {
  return Object.fromEntries(
    previa.pessoas.map((p) => [
      chaveDaPessoa(p.nome),
      p.participacaoId ?? (previa.colunaDaPessoa === null ? minhaParticipacaoId : null) ?? "",
    ]),
  );
}

export const temProblema = (jogo: JogoDaPlanilha) => jogo.erros.length > 0;

/**
 * Jogos sem erro e com dono. O repetido na planilha só vale se o primeiro igual ficou de fora
 * (ex.: era de alguém marcado como "não importar").
 */
export function jogosParaGravar(previa: PreviaDaPlanilha, donos: Donos) {
  const vistos = new Set<string>();
  return previa.jogos.flatMap((j) => {
    const participacaoId = donos[chaveDaPessoa(j.pessoa)];
    if (!participacaoId || j.erros.some((e) => e !== "JogoRepetidoNaPlanilha")) return [];
    const chave = [...j.dezenas].sort((a, b) => a - b).join("-");
    if (vistos.has(chave)) return [];
    vistos.add(chave);
    return [{ linha: j.linha, participacaoId, dezenas: j.dezenas }];
  });
}

/** CSV que o Excel em português abre direto: ponto e vírgula e BOM (acentos). Uma linha por pessoa, para preencher. */
export function modeloDePlanilha(nomes: string[], dezenasPorJogo: number): string {
  const cabecalho = ["Nome", ...Array.from({ length: dezenasPorJogo }, (_, i) => `D${i + 1}`)];
  const linhas = nomes.map((nome) => [celula(nome), ...Array<string>(dezenasPorJogo).fill("")]);
  return "﻿" + [cabecalho, ...linhas].map((l) => l.join(";")).join("\r\n") + "\r\n";
}

function celula(texto: string): string {
  // Nome começando com = + - @ seria executado como fórmula pelo Excel.
  const seguro = /^[=+\-@\t\r]/.test(texto) ? `'${texto}` : texto;
  return /[;"\r\n]/.test(seguro) ? `"${seguro.replaceAll('"', '""')}"` : seguro;
}
