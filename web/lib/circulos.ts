// Acha as dezenas dentro de círculos, como no print de "Apostas da compra" do app da Caixa: o OCR não lê número com
// contorno em volta, então ele recebe só o que está dentro dos círculos.

/** O miolo de um círculo: os pontos escuros cercados pelo contorno claro. */
export interface Circulo {
  x: number;
  y: number;
  largura: number;
  altura: number;
  /** Para cada linha do miolo, onde ele começa e acaba; o que há de claro no meio é a dezena. */
  de: number[];
  ate: number[];
}

/** Uma ou duas bolas soltas são ícones da tela, não um jogo. */
const MINIMO_NA_LINHA = 3;

/** `claro` tem 1 nos pontos claros. Devolve os círculos linha a linha, de cima para baixo. */
export function acharCirculos(claro: Uint8Array, largura: number, altura: number): Circulo[][] {
  const visto = Uint8Array.from(claro);
  const fila = new Int32Array(claro.length);
  const circulos: Circulo[] = [];
  for (let inicio = 0; inicio < claro.length; inicio++) {
    if (visto[inicio]) continue;
    // Junta todos os pontos escuros ligados a este; no fim, a fila tem a mancha inteira.
    let tamanho = 0;
    const visitar = (i: number) => {
      if (visto[i]) return;
      visto[i] = 1;
      fila[tamanho++] = i;
    };
    visitar(inicio);
    let [x0, y0, x1, y1] = [largura, altura, 0, 0];
    for (let n = 0; n < tamanho; n++) {
      const i = fila[n];
      const x = i % largura;
      const y = (i - x) / largura;
      x0 = Math.min(x0, x);
      x1 = Math.max(x1, x);
      y0 = Math.min(y0, y);
      y1 = Math.max(y1, y);
      if (x > 0) visitar(i - 1);
      if (x < largura - 1) visitar(i + 1);
      if (y > 0) visitar(i - largura);
      if (y < altura - 1) visitar(i + largura);
    }
    const caixa = { x: x0, y: y0, largura: x1 - x0 + 1, altura: y1 - y0 + 1 };
    if (!pareceCirculo(caixa, tamanho, largura)) continue;
    const de = new Array<number>(caixa.altura).fill(largura);
    const ate = new Array<number>(caixa.altura).fill(0);
    for (const i of fila.subarray(0, tamanho)) {
      const x = i % largura;
      const linha = (i - x) / largura - y0;
      de[linha] = Math.min(de[linha], x);
      ate[linha] = Math.max(ate[linha], x);
    }
    circulos.push({ ...caixa, de, ate });
  }
  return emLinhas(circulos);
}

function pareceCirculo({ largura, altura }: Pick<Circulo, "largura" | "altura">, pontos: number, larguraDaTela: number) {
  const cheio = pontos / (largura * altura);
  // O último da tela pode aparecer cortado; até um quarto a menos, a dezena ainda está inteira.
  return largura >= larguraDaTela * 0.04 && largura <= larguraDaTela * 0.2 && altura <= largura * 1.12 && altura >= largura * 0.75 && cheio > 0.5 && cheio < 0.88;
}

function emLinhas(circulos: Circulo[]): Circulo[][] {
  const linhas: Circulo[][] = [];
  for (const c of [...circulos].sort((a, b) => a.y - b.y)) {
    const linha = linhas.find(([l]) => Math.abs(l.y - c.y) < l.largura * 0.3 && Math.abs(l.largura - c.largura) < l.largura * 0.15);
    if (linha) linha.push(c);
    else linhas.push([c]);
  }
  for (const linha of linhas) linha.sort((a, b) => a.x - b.x);
  // Jogo com mais dezenas continua embaixo, e a linha de baixo pode ter uma bola só.
  let anterior: Circulo | null = null;
  return linhas.filter(([c, ...outros]) => {
    const continua: boolean = anterior !== null && Math.abs(c.x - anterior.x) < c.largura * 0.3 && c.y - anterior.y < c.largura * 1.6;
    const vale = outros.length + 1 >= MINIMO_NA_LINHA || continua;
    if (vale) anterior = c;
    return vale;
  });
}
