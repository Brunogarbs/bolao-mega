import { formatarDezena, NOMES_DAS_LOTERIAS, plural } from "./formatos";
import type { Bolao, Jogo } from "./tipos";

/** Endereço muito longo pode não abrir; a mensagem é cortada antes disso, dizendo quantos jogos ficaram de fora. */
const MAIOR_ENDERECO = 6000;

const enderecoCom = (texto: string) => `https://wa.me/?text=${encodeURIComponent(texto)}`;

/** Abre o WhatsApp com a lista do que falta apostar já escrita; a pessoa escolhe para quem mandar. */
export function linkDosFaltantes(bolao: Pick<Bolao, "nome" | "loteria" | "concurso">, faltam: Pick<Jogo, "numero" | "dezenas" | "participacaoId" | "autorNome">[]): string {
  // Pela participação, e não pelo nome: duas pessoas podem ter o mesmo.
  const porPessoa = new Map<string, typeof faltam>();
  for (const j of faltam) porPessoa.set(j.participacaoId, [...(porPessoa.get(j.participacaoId) ?? []), j]);
  const ordenados = [...porPessoa.values()].flat();

  const escrever = (quantos: number) => {
    const linhas = [`*${bolao.nome}*`, `${NOMES_DAS_LOTERIAS[bolao.loteria]}, concurso ${bolao.concurso}`, `Falta apostar ${plural(faltam.length, "jogo", "jogos")}:`];
    ordenados.slice(0, quantos).forEach((j, i) => {
      if (j.participacaoId !== ordenados[i - 1]?.participacaoId) linhas.push("", `*${j.autorNome}*`);
      linhas.push(`Jogo ${j.numero}: ${j.dezenas.map(formatarDezena).join(" ")}`);
    });
    const deFora = faltam.length - quantos;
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
