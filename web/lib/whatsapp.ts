import { formatarDezena, NOMES_DAS_LOTERIAS, plural } from "./formatos";
import type { Bolao, Jogo } from "./tipos";

/** Endereço muito longo pode não abrir; a mensagem é cortada antes disso, dizendo quantos jogos ficaram de fora. */
const MAIOR_ENDERECO = 6000;

const enderecoCom = (texto: string) => `https://wa.me/?text=${encodeURIComponent(texto)}`;

export type Situacao = "faltantes" | "apostados";

const titulo = (situacao: Situacao, total: number) =>
  situacao === "faltantes" ? `Falta apostar ${plural(total, "jogo", "jogos")}:` : `${plural(total, "jogo já apostado", "jogos já apostados")}:`;

/** Abre o WhatsApp com a lista dos jogos já escrita; a pessoa escolhe para quem mandar. */
export function linkDosJogos(bolao: Pick<Bolao, "nome" | "loteria" | "concurso">, situacao: Situacao, jogos: Pick<Jogo, "numero" | "dezenas" | "participacaoId" | "autorNome">[]): string {
  // Pela participação, e não pelo nome: duas pessoas podem ter o mesmo.
  const porPessoa = new Map<string, typeof jogos>();
  for (const j of jogos) porPessoa.set(j.participacaoId, [...(porPessoa.get(j.participacaoId) ?? []), j]);
  const ordenados = [...porPessoa.values()].flat();

  const escrever = (quantos: number) => {
    const linhas = [`*${bolao.nome}*`, `${NOMES_DAS_LOTERIAS[bolao.loteria]}, concurso ${bolao.concurso}`, titulo(situacao, jogos.length)];
    ordenados.slice(0, quantos).forEach((j, i) => {
      if (j.participacaoId !== ordenados[i - 1]?.participacaoId) linhas.push("", `*${j.autorNome}*`);
      linhas.push(`Jogo ${j.numero}: ${j.dezenas.map(formatarDezena).join(" ")}`);
    });
    const deFora = jogos.length - quantos;
    if (deFora > 0) linhas.push("", `E mais ${plural(deFora, "jogo", "jogos")}: veja a lista completa no app.`);
    return enderecoCom(linhas.join("\n"));
  };

  let quantos = ordenados.length;
  let link = escrever(quantos);
  while (link.length > MAIOR_ENDERECO && quantos > 1) {
    quantos = Math.max(1, Math.min(quantos - 1, Math.floor((quantos * MAIOR_ENDERECO) / link.length)));
    link = escrever(quantos);
  }
  return link;
}
