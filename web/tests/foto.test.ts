import { describe, expect, it } from "vitest";
import { caberEm, MAIOR_ARQUIVO, prepararBilhete } from "@/lib/foto";

describe("foto do bilhete", () => {
  it("Foto_grande_e_reduzida_na_proporcao", () => {
    expect(caberEm(4000, 3000)).toEqual({ largura: 2000, altura: 1500 });
    expect(caberEm(1500, 6000)).toEqual({ largura: 500, altura: 2000 });
  });
  it("Foto_pequena_nao_e_aumentada", () => {
    expect(caberEm(800, 600)).toEqual({ largura: 800, altura: 600 });
  });
  it("PDF_vai_como_esta_mas_tem_limite", async () => {
    const pdf = new File(["%PDF-1.7"], "bilhete.pdf", { type: "application/pdf" });
    expect(await prepararBilhete(pdf)).toBe(pdf);
    const enorme = new File([new Uint8Array(MAIOR_ARQUIVO + 1)], "bilhete.pdf", { type: "application/pdf" });
    await expect(prepararBilhete(enorme)).rejects.toThrow("muito grande");
  });
});
