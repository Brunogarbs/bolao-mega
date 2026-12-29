// Entende o texto lido de um bilhete da lotérica e cruza com os jogos do bolão. A leitura da imagem fica em leitorDeBilhete.ts.

import { formatarDezena } from "./formatos";

/** Um jogo como saiu do bilhete; `null` é uma dezena que não deu para ler. */
export type JogoLido = (number | null)[];

export interface TextoDoBilhete {
  jogos: JogoLido[];
  /** Concursos em que o bilhete vale (a teimosinha vale em vários); `null` se não deu para ler. */
  concursos: { de: number; ate: number } | null;
}

interface JogoCadastrado {
  id: string;
  dezenas: number[];
  chave: string;
}

export interface JogoSemPar<T> {
  dezenas: JogoLido;
  /** Único jogo do bolão quase igual: leitura ruim ou número cadastrado errado. */
  parecido: T | null;
}

export interface Cruzamento<T> {
  encontrados: T[];
  semPar: JogoSemPar<T>[];
}

/** Letras que o leitor confunde com algarismos na impressão da lotérica. */
const PARECE_NUMERO: Record<string, string> = { O: "0", o: "0", D: "0", Q: "0", p: "0", l: "1", I: "1", i: "1", "|": "1", Z: "2", z: "2", S: "5", s: "5", B: "8", g: "9", q: "9" };

/** Dezena de um algarismo só vale onde o bilhete não põe zero à esquerda; no outro formato é um "04" lido pela metade. */
function lerDezena(pedaco: string, semZeros: boolean): number | null {
  if (pedaco.length !== 2 && !(semZeros && pedaco.length === 1)) return null;
  const numero = [...pedaco].map((c) => PARECE_NUMERO[c] ?? c).join("");
  if (!/^\d{1,2}$/.test(numero)) return null;
  const dezena = Number(numero);
  return dezena >= 1 && dezena <= 60 ? dezena : null;
}

/** "Aposta A: 2 - 7…", do app da Caixa. O leitor come espaços e troca a letra ("Aposta €:"), então ela não importa. */
const ROTULO_DO_APP = /^\W*aposta(?!s\b)\s*(?:[^\d\s:;.]{0,3}|\d{1,2})\s*[:;.]\s*(?=\S)/i;
/** Rótulo irreconhecível seguido só de dezenas com hífen: os números dizem que é um jogo. */
const ROTULO_ESTRANHO = /^\D{1,12}(?=\d{1,2}(?:\s*[-–—.]\s*\d{1,2}){3,}\W*$)/;
/** "A 04 08…", "B) 04…", "1: 04…", "Jogo 2 - 04…". Só o que vem antes das dezenas. */
const ROTULO = /^\W*(?:[A-Za-z]|jogo\s*\d{1,4}|\d{1,4}(?=\s*[).:ªº]))\s*[).:ªº-]*\s+(?=\S)/i;

/** "08 | 13 | 15…", do comprovante das Loterias Online. Em foto, a barra também sai como colchete ou parêntese. Pode quebrar no meio, então a linha às vezes começa ou acaba na barra. */
const COM_BARRAS = /^(?=.*[|¦[\]()])[\s|¦[\]()]*\d{2}(?:\s*[|¦[\]()]+\s*\d{2})*[\s|¦[\]()]*$/;
/** O mesmo, com a barra lida como "I", "l", "1"…; só vale se ela se repete entre todas as dezenas. */
const COM_BARRAS_TROCADAS = /^\W*[\dA-Za-z]{2}(?:(?:\s*[|¦[\]()]+\s*|\s+[Il1!/]\s+)[\dA-Za-z]{2}){3,}\W*$/;

/** Troca por espaço a barra que separa dezenas; a que faz parte de uma ("|5") fica, porque é um 1 mal lido. */
function tirarBarras(linha: string): string {
  if (COM_BARRAS.test(linha)) return linha.replace(/[|¦[\]()]/g, " ");
  return COM_BARRAS_TROCADAS.test(linha) ? linha.replace(/\s*[|¦[\]()]+\s*|\s+[Il1!/]\s+/g, " ") : linha;
}

/** Dezenas de uma linha do bilhete, ou `null` se ela é outra coisa (data, valor, código). */
function lerLinha(linha: string, continuaSemZeros: boolean): { rotulada: boolean; doApp: boolean; semZeros: boolean; dezenas: JogoLido } | null {
  const doApp = ROTULO_DO_APP.test(linha);
  const semRotulo = linha.replace(doApp ? ROTULO_DO_APP : ROTULO.test(linha) ? ROTULO : ROTULO_ESTRANHO, "");
  const pedacos = tirarBarras(semRotulo).split(/[\s.\-–—_*]+/).filter((p) => /[\p{L}\d|]/u.test(p));
  // Data, hora, valor e código de barras têm pedaços longos ou com pontuação no meio.
  // Com o rótulo do app é aposta com certeza: o que não der para ler fica ilegível, mas a linha não some.
  if (pedacos.length === 0 || (!doApp && pedacos.some((p) => p.length > 3 || /[/:,$]\S/.test(p)))) return null;
  // O app da Caixa escreve "2 - 7 - 16"; a lotérica, "02 07 16".
  const semZeros = (doApp || continuaSemZeros || /[\dA-Za-z]\s*[-–—]\s*[\dA-Za-z]/.test(semRotulo)) && !pedacos.some((p) => /^[0Oo]./.test(p));
  const dezenas = pedacos.map((p) => lerDezena(p, semZeros));
  const boas = dezenas.filter((d) => d !== null).length;
  if (!doApp && (!/\d/.test(semRotulo) || boas === 0 || boas < dezenas.length * 0.6)) return null;
  return { rotulada: semRotulo !== linha, doApp, semZeros, dezenas };
}

/** Separa os jogos do texto. Jogo com muitas dezenas ocupa mais de uma linha, então elas se juntam até completar. */
export function lerTextoDoBilhete(texto: string, dezenasPorJogo: number): TextoDoBilhete {
  const jogos: JogoLido[] = [];
  let atual: JogoLido = [];
  let semZeros = false;
  let doApp = false;

  function fechar() {
    // Com menos da metade legível é ruído da imagem, não um jogo.
    if (doApp || atual.filter((d) => d !== null).length >= Math.max(3, dezenasPorJogo / 2)) jogos.push(atual);
    atual = [];
    doApp = false;
  }

  for (const linha of texto.split("\n")) {
    if (!linha.trim()) continue;
    const lida = lerLinha(linha, atual.length > 0 && semZeros);
    if (!lida) {
      fechar();
      continue;
    }
    const { rotulada, dezenas } = lida;
    semZeros = lida.semZeros;
    if (rotulada || atual.length + dezenas.length > dezenasPorJogo) fechar();
    // Sujeira na borda do papel vira um pedaço a mais na ponta da linha.
    while (dezenas.length > dezenasPorJogo && dezenas.at(-1) === null) dezenas.pop();
    while (dezenas.length > dezenasPorJogo && dezenas[0] === null) dezenas.shift();
    if (dezenas.length > dezenasPorJogo && dezenas.length % dezenasPorJogo === 0) {
      for (let i = 0; i < dezenas.length; i += dezenasPorJogo) {
        atual = dezenas.slice(i, i + dezenasPorJogo);
        fechar();
      }
      continue;
    }
    doApp ||= lida.doApp;
    atual = [...atual, ...dezenas];
    if (atual.length >= dezenasPorJogo) fechar();
  }
  fechar();

  const concurso = /conc[^\d\n]{0,12}(\d{4})(?!\d)(?:[^\S\n]*(?:a|à|até|-)[^\S\n]*(\d{4})(?!\d))?/i.exec(texto) ?? /mero do concurso[^\n]*\n+\s*(\d{4})(?![\d-])/i.exec(texto);
  return { jogos, concursos: concurso ? { de: Number(concurso[1]), ate: Number(concurso[2] ?? concurso[1]) } : null };
}

/** Mesmo formato da chave que a Api gera; `null` se o jogo não foi lido por inteiro. */
export function chaveDe(lido: JogoLido): string | null {
  const dezenas = lido.filter((d) => d !== null);
  if (dezenas.length !== lido.length || new Set(dezenas).size !== lido.length) return null;
  return dezenas.sort((a, b) => a - b).map(formatarDezena).join("-");
}

/** Difere em uma dezena, ou em até duas quando a diferença é só o que não deu para ler. */
function saoParecidos(lido: JogoLido, dezenas: number[]) {
  const legiveis = lido.filter((d) => d !== null);
  const iguais = legiveis.filter((d) => dezenas.includes(d)).length;
  return Math.abs(lido.length - dezenas.length) <= 1 && (iguais >= dezenas.length - 1 || (iguais === legiveis.length && iguais >= dezenas.length - 2));
}

/** Só conta como encontrado o jogo com todas as dezenas iguais; o quase igual fica para a pessoa conferir. */
export function cruzarJogos<T extends JogoCadastrado>(lidos: JogoLido[], jogos: T[]): Cruzamento<T> {
  const porChave = new Map(jogos.map((j) => [j.chave, j]));
  const encontrados = new Map<string, T>();
  const sobraram: JogoLido[] = [];
  for (const lido of lidos) {
    const chave = chaveDe(lido);
    const jogo = chave === null ? undefined : porChave.get(chave);
    if (jogo) encontrados.set(jogo.id, jogo);
    else sobraram.push(lido);
  }
  const semPar = sobraram.map((dezenas) => {
    const parecidos = jogos.filter((j) => !encontrados.has(j.id) && saoParecidos(dezenas, j.dezenas));
    return { dezenas, parecido: parecidos.length === 1 ? parecidos[0] : null };
  });
  return { encontrados: [...encontrados.values()], semPar };
}

/**
 * A mesma foto é lida mais de uma vez, com tratamentos diferentes. Vale todo jogo que alguma leitura achou inteiro; o que
 * ficou sem par vem da melhor leitura, menos o que outra leitura já resolveu.
 */
export function juntarLeituras<T extends JogoCadastrado>(leituras: TextoDoBilhete[], jogos: T[]): Cruzamento<T> & Pick<TextoDoBilhete, "concursos"> {
  const cruzados = leituras.map((l) => cruzarJogos(l.jogos, jogos));
  const encontrados = [...new Map(cruzados.flatMap((c) => c.encontrados).map((j) => [j.id, j])).values()];
  const melhor = cruzados.reduce<Cruzamento<T> | null>(
    (m, c) => (!m || c.encontrados.length > m.encontrados.length || (c.encontrados.length === m.encontrados.length && c.semPar.length > m.semPar.length) ? c : m),
    null,
  );
  const soEmOutra = encontrados.filter((j) => !melhor?.encontrados.includes(j));
  const semPar = (melhor?.semPar ?? []).filter((s) => !soEmOutra.some((j) => j.dezenas.filter((d) => s.dezenas.includes(d)).length >= j.dezenas.length - 2));
  return { encontrados, semPar, concursos: leituras.find((l) => l.concursos)?.concursos ?? null };
}

export const valeNoConcurso = (concursos: TextoDoBilhete["concursos"], concurso: number) => !concursos || (concursos.de <= concurso && concurso <= concursos.ate);

interface PedacoDoPdf {
  texto: string;
  x: number;
  y: number;
  largura: number;
  altura: number;
}

/** O PDF guarda pedaços soltos com a posição; aqui eles voltam a ser linhas, na ordem em que se lê. */
export function montarLinhas(pedacos: PedacoDoPdf[]): string {
  const linhas: PedacoDoPdf[][] = [];
  for (const p of pedacos.filter((p) => p.texto.trim()).sort((a, b) => b.y - a.y)) {
    const linha = linhas.at(-1);
    if (linha && Math.abs(linha[0].y - p.y) <= Math.max(2, p.altura / 2)) linha.push(p);
    else linhas.push([p]);
  }
  return linhas
    .map((linha) =>
      linha
        .sort((a, b) => a.x - b.x)
        .reduce((texto, p, i) => {
          const antes = linha[i - 1];
          const colado = antes && p.x - (antes.x + antes.largura) < p.altura * 0.15;
          return texto + (i === 0 || colado ? "" : " ") + p.texto;
        }, ""),
    )
    .join("\n");
}
