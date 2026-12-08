import { describe, expect, it } from "vitest";
import { apostasSimples, combinacoes } from "@/lib/combinatoria";
import { formatarDezena, formatarMoeda, lerMoeda } from "@/lib/formatos";

describe("lerMoeda", () => {
  it.each([
    ["50", 50],
    ["50,00", 50],
    ["R$ 1.234,56", 1234.56],
    ["50.5", 50.5],
    ["0,1", 0.1],
  ])("Le_%s", (texto, esperado) => {
    expect(lerMoeda(texto)).toBe(esperado);
  });
  it("Vazio_ou_invalido_e_null", () => {
    expect(lerMoeda("")).toBeNull();
    expect(lerMoeda("abc")).toBeNull();
  });
});

describe("formatacao", () => {
  it("Moeda_em_reais", () => {
    expect(formatarMoeda(1234.5).replace(/\s/g, " ")).toBe("R$ 1.234,50");
  });
  it("Dezena_com_dois_digitos", () => {
    expect(formatarDezena(4)).toBe("04");
  });
});

describe("combinacoes", () => {
  // Tabela de preços do escopo: quantidade de apostas simples por tamanho de jogo.
  it.each([
    [6, 1],
    [7, 7],
    [8, 28],
    [10, 210],
    [15, 5005],
    [20, 38760],
  ])("Jogo_de_%i_dezenas_vale_%i_apostas", (n, apostas) => {
    expect(apostasSimples(n)).toBe(apostas);
  });
  it("K_maior_que_n_e_zero", () => {
    expect(combinacoes(3, 6)).toBe(0);
  });
});
