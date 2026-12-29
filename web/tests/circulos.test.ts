import { describe, expect, it } from "vitest";
import { acharCirculos } from "@/lib/circulos";

const [LARGURA, ALTURA, RAIO] = [700, 500, 34];

/** Fundo escuro, contornos claros de 3 pontos e um traço claro no meio, no lugar da dezena. */
function desenhar(centros: [number, number][], corte = ALTURA) {
  const claro = new Uint8Array(LARGURA * ALTURA);
  for (let y = 0; y < ALTURA; y++)
    for (let x = 0; x < LARGURA; x++) {
      const pintado = centros.some(([cx, cy]) => {
        const d = Math.hypot(x - cx, y - cy);
        return (d >= RAIO && d < RAIO + 3) || (Math.abs(x - cx) < 14 && Math.abs(y - cy) < 5);
      });
      if (pintado || y >= corte) claro[y * LARGURA + x] = 1;
    }
  return claro;
}
const fileira = (y: number, quantos = 6) => Array.from({ length: quantos }, (_, i): [number, number] => [200 + i * 80, y]);
const contar = (claro: Uint8Array) => acharCirculos(claro, LARGURA, ALTURA).map((l) => l.length);

describe("acharCirculos", () => {
  it("Separa_as_fileiras_de_cima_para_baixo_e_da_esquerda_para_a_direita", () => {
    const linhas = acharCirculos(desenhar([...fileira(300), ...fileira(100)]), LARGURA, ALTURA);
    expect(linhas.map((l) => l.length)).toEqual([6, 6]);
    expect(linhas[0][0].y).toBeLessThan(linhas[1][0].y);
    expect(linhas[0].map((c) => c.x)).toEqual([...linhas[0].map((c) => c.x)].sort((a, b) => a - b));
  });
  it("O_miolo_inclui_a_dezena_e_nao_o_contorno", () => {
    const claro = desenhar(fileira(100));
    const [[c]] = acharCirculos(claro, LARGURA, ALTURA);
    const claros = c.de.flatMap((de, y) => Array.from({ length: c.ate[y] - de + 1 }, (_, i) => claro[(c.y + y) * LARGURA + de + i])).filter(Boolean);
    expect(claros).toHaveLength(27 * 9);
  });
  it("Fileira_um_pouco_cortada_no_fim_da_tela_ainda_vale", () => expect(contar(desenhar(fileira(400), 425))).toEqual([6]));
  it("Fileira_cortada_perto_da_dezena_nao_vale", () => expect(contar(desenhar(fileira(400), 412))).toEqual([]));
  it("Circulo_solto_e_icone_e_nao_jogo", () => expect(contar(desenhar([[600, 60]]))).toEqual([]));
  it("Jogo_com_mais_dezenas_continua_na_linha_de_baixo", () => expect(contar(desenhar([...fileira(100), ...fileira(180, 1)]))).toEqual([6, 1]));
  it("Tela_sem_circulos_nao_acha_nada", () => expect(contar(new Uint8Array(LARGURA * ALTURA))).toEqual([]));
});
