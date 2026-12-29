import type { Worker } from "tesseract.js";
import { juntarLeituras, lerTextoDoBilhete, montarLinhas, type TextoDoBilhete } from "./bilhete";
import { acharCirculos } from "./circulos";
import type { Jogo } from "./tipos";

/** Arquivos do leitor, copiados por scripts/copiar-leitor.mjs. */
const PASTA = "/leitor";
/** Com menos que isto as dezenas ficam pequenas demais; com mais, o celular só demora. */
const LADO_IDEAL = 2000;
/** O comprovante do app da Caixa é comprido e estreito: só pelo lado maior, a letra ficaria miúda. */
const LARGURA_MINIMA = 1200;
const MAXIMO_DE_PONTOS = 8_000_000;
const MAXIMO_DE_PAGINAS = 20;

export type LeituraDoBilhete = ReturnType<typeof juntarLeituras<Jogo>>;

/** O arquivo não abre (estragado, com senha); os outros ainda podem ser lidos. */
export class ArquivoIlegivel extends Error {}

export interface LeitorDeBilhetes {
  ler(arquivo: Blob): Promise<LeituraDoBilhete>;
  encerrar(): Promise<void>;
}

/**
 * Lê os jogos de fotos e PDFs no próprio aparelho: a imagem não sai dele. O leitor (uns 5 MB) só é baixado no primeiro
 * uso e fica guardado no navegador.
 */
export function criarLeitor(jogos: Jogo[], dezenasPorJogo: number): LeitorDeBilhetes {
  let ocr: Promise<Worker> | undefined;

  async function lerImagem(origem: HTMLCanvasElement): Promise<TextoDoBilhete[]> {
    const worker = await (ocr ??= iniciarOcr());
    const leituras: TextoDoBilhete[] = [];
    const ler = async (tela: HTMLCanvasElement) => {
      const { data } = await worker.recognize(tela, { rotateAuto: true });
      const leitura = lerTextoDoBilhete(data.text, dezenasPorJogo);
      leituras.push(leitura);
      return leitura.jogos.length;
    };
    const resolvido = () => {
      const { encontrados, semPar } = juntarLeituras(leituras, jogos);
      return encontrados.length > 0 && semPar.length === 0;
    };

    const dezenas = isolarCirculos(origem);
    if (dezenas) {
      const { data } = await worker.recognize(dezenas);
      const { jogos: lidos } = lerTextoDoBilhete(data.text, dezenasPorJogo);
      if (lidos.length > 0) {
        // Da tela inteira só interessa o concurso: os círculos viram letras soltas.
        const { data } = await worker.recognize(origem);
        return [{ jogos: lidos, concursos: lerTextoDoBilhete(data.text, dezenasPorJogo).concursos }];
      }
    }

    // Sem sombra primeiro. A segunda leitura sempre acontece: jogo que a primeira pulou não deixa rastro.
    const lidos = (await ler(tirarSombra(origem))) + (await ler(origem));
    if (lidos > 0) return leituras;
    // Nada legível: a foto pode estar deitada ou de cabeça para baixo.
    for (const graus of [90, 270, 180]) {
      await ler(tirarSombra(girar(origem, graus)));
      if (resolvido()) break;
    }
    return leituras;
  }

  return {
    async ler(arquivo) {
      const leituras = (await ehPdf(arquivo)) ? await lerPdf(arquivo, dezenasPorJogo, lerImagem) : [await lerImagem(await paraTela(arquivo))];
      // Cada página é um bilhete à parte: as leituras só se completam dentro da mesma página.
      const paginas = leituras.map((l) => juntarLeituras(l, jogos));
      return {
        encontrados: [...new Map(paginas.flatMap((p) => p.encontrados).map((j) => [j.id, j])).values()],
        semPar: paginas.flatMap((p) => p.semPar),
        concursos: paginas.find((p) => p.concursos)?.concursos ?? null,
      };
    },
    async encerrar() {
      await ocr?.then((w) => w.terminate()).catch(() => {});
    },
  };
}

async function iniciarOcr(): Promise<Worker> {
  const { createWorker, PSM } = await import("tesseract.js");
  const worker = await createWorker("eng", 1, {
    workerPath: `${PASTA}/worker.min.js`,
    corePath: PASTA,
    langPath: PASTA,
    // Direto do site, e não de um blob, para a CSP não precisar liberar blob.
    workerBlobURL: false,
  });
  await worker.setParameters({ tessedit_pageseg_mode: PSM.SINGLE_BLOCK });
  return worker;
}

const ehPdf = async (arquivo: Blob) => (await arquivo.slice(0, 5).text()) === "%PDF-";

async function lerPdf(arquivo: Blob, dezenasPorJogo: number, lerImagem: (tela: HTMLCanvasElement) => Promise<TextoDoBilhete[]>) {
  const { getDocument, GlobalWorkerOptions } = await import("pdfjs-dist/legacy/build/pdf.mjs");
  GlobalWorkerOptions.workerSrc = `${PASTA}/pdf.worker.min.mjs`;
  const tarefa = getDocument({ data: new Uint8Array(await arquivo.arrayBuffer()) });
  try {
    const pdf = await tarefa.promise.catch((e) => {
      // Só culpa o arquivo quando é ele; leitor que não carregou é falha de verdade.
      if (["InvalidPDFException", "PasswordException"].includes(e?.name)) throw new ArquivoIlegivel("Não foi possível abrir o PDF.");
      throw e;
    });
    const paginas: TextoDoBilhete[][] = [];
    for (let n = 1; n <= Math.min(pdf.numPages, MAXIMO_DE_PAGINAS); n++) {
      const pagina = await pdf.getPage(n);
      const { items } = await pagina.getTextContent();
      const texto = montarLinhas(
        items.flatMap((i) => ("str" in i ? [{ texto: i.str, x: i.transform[4], y: i.transform[5], largura: i.width, altura: i.height }] : [])),
      );
      // PDF feito pelo app da Caixa traz o texto, que é exato; o escaneado é só uma imagem.
      const leitura = lerTextoDoBilhete(texto, dezenasPorJogo);
      if (leitura.jogos.length > 0) {
        paginas.push([leitura]);
        continue;
      }
      const tamanho = pagina.getViewport({ scale: 1 });
      const viewport = pagina.getViewport({ scale: escalaIdeal(tamanho.width, tamanho.height) });
      const tela = novaTela(viewport.width, viewport.height);
      await pagina.render({ canvas: tela, viewport }).promise;
      paginas.push(await lerImagem(tela));
    }
    return paginas;
  } finally {
    await tarefa.destroy();
  }
}

function escalaIdeal(largura: number, altura: number) {
  const escala = Math.max(LADO_IDEAL / Math.max(largura, altura), LARGURA_MINIMA / Math.min(largura, altura));
  return Math.min(escala, Math.sqrt(MAXIMO_DE_PONTOS / (largura * altura)));
}

function novaTela(largura: number, altura: number) {
  const tela = document.createElement("canvas");
  tela.width = Math.max(1, Math.round(largura));
  tela.height = Math.max(1, Math.round(altura));
  return tela;
}

function pincelDe(tela: HTMLCanvasElement) {
  const pincel = tela.getContext("2d", { willReadFrequently: true });
  if (!pincel) throw new Error("Seu navegador não conseguiu ler a foto.");
  return pincel;
}

async function paraTela(arquivo: Blob) {
  const imagem = await createImageBitmap(arquivo, { imageOrientation: "from-image" }).catch(() => null);
  if (!imagem) throw new ArquivoIlegivel("Não foi possível abrir a foto do bilhete.");
  try {
    const escala = Math.min(3, escalaIdeal(imagem.width, imagem.height));
    const tela = novaTela(imagem.width * escala, imagem.height * escala);
    const pincel = pincelDe(tela);
    pincel.fillStyle = "#fff";
    pincel.fillRect(0, 0, tela.width, tela.height);
    pincel.drawImage(imagem, 0, 0, tela.width, tela.height);
    return tela;
  } finally {
    imagem.close();
  }
}

function girar(origem: HTMLCanvasElement, graus: number) {
  const deitada = graus % 180 !== 0;
  const tela = novaTela(deitada ? origem.height : origem.width, deitada ? origem.width : origem.height);
  const pincel = pincelDe(tela);
  pincel.translate(tela.width / 2, tela.height / 2);
  pincel.rotate((graus * Math.PI) / 180);
  pincel.drawImage(origem, -origem.width / 2, -origem.height / 2);
  return tela;
}

/** Preto no branco comparando cada ponto com a média em volta: sombra e papel amarelado somem, a impressão fica. */
function tirarSombra(origem: HTMLCanvasElement) {
  const { width: l, height: a } = origem;
  const imagem = pincelDe(origem).getImageData(0, 0, l, a);
  const p = imagem.data;
  const cinza = new Uint8Array(l * a);
  // Soma acumulada: a média de qualquer janela sai com quatro leituras.
  const soma = new Float64Array((l + 1) * (a + 1));
  for (let y = 0; y < a; y++) {
    let daLinha = 0;
    for (let x = 0; x < l; x++) {
      const i = y * l + x;
      cinza[i] = (p[i * 4] * 299 + p[i * 4 + 1] * 587 + p[i * 4 + 2] * 114) / 1000;
      daLinha += cinza[i];
      soma[(y + 1) * (l + 1) + x + 1] = soma[y * (l + 1) + x + 1] + daLinha;
    }
  }
  const raio = Math.max(8, Math.round(Math.max(l, a) / 50));
  for (let y = 0; y < a; y++) {
    const y0 = Math.max(0, y - raio);
    const y1 = Math.min(a, y + raio + 1);
    for (let x = 0; x < l; x++) {
      const x0 = Math.max(0, x - raio);
      const x1 = Math.min(l, x + raio + 1);
      const total = soma[y1 * (l + 1) + x1] - soma[y0 * (l + 1) + x1] - soma[y1 * (l + 1) + x0] + soma[y0 * (l + 1) + x0];
      const i = y * l + x;
      const cor = cinza[i] * (x1 - x0) * (y1 - y0) < total * 0.82 ? 0 : 255;
      p[i * 4] = p[i * 4 + 1] = p[i * 4 + 2] = cor;
      p[i * 4 + 3] = 255;
    }
  }
  const tela = novaTela(l, a);
  pincelDe(tela).putImageData(imagem, 0, 0);
  return tela;
}

/** Uma imagem só com as dezenas que estavam em círculos, preto no branco, uma linha para cada fileira; `null` se não há círculos. */
function isolarCirculos(origem: HTMLCanvasElement) {
  const { width: l, height: a } = origem;
  const p = pincelDe(origem).getImageData(0, 0, l, a).data;
  // Pelo canal mais escuro, o branco se separa de qualquer fundo colorido.
  const brancura = new Uint8Array(l * a);
  for (let i = 0; i < brancura.length; i++) brancura[i] = Math.min(p[i * 4], p[i * 4 + 1], p[i * 4 + 2]);
  const linhas = acharCirculos(
    brancura.map((b) => (b > 128 ? 1 : 0)),
    l,
    a,
  );
  if (linhas.length === 0) return null;

  const lado = Math.max(...linhas.flat().map((c) => c.largura));
  const tela = novaTela((Math.max(...linhas.map((c) => c.length)) + 1) * lado, (linhas.length + 1) * lado);
  const pincel = pincelDe(tela);
  const imagem = pincel.createImageData(tela.width, tela.height);
  imagem.data.fill(255);
  linhas.forEach((linha, n) =>
    linha.forEach((c, coluna) => {
      // Sem a beirada: o fio cinza que sobra do contorno já basta para o OCR não ler a dezena.
      const beirada = Math.ceil(c.largura * 0.06);
      for (let y = beirada; y < c.altura - beirada; y++) {
        for (let x = c.de[y] + beirada; x <= c.ate[y] - beirada; x++) {
          const cor = 255 - brancura[(c.y + y) * l + x];
          const destino = (Math.round((n + 0.5) * lado + y) * tela.width + Math.round((coluna + 0.5) * lado) + x - c.x) * 4;
          imagem.data[destino] = imagem.data[destino + 1] = imagem.data[destino + 2] = cor;
        }
      }
    }),
  );
  pincel.putImageData(imagem, 0, 0);
  return tela;
}
