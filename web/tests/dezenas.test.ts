import { describe, expect, it } from "vitest";
import { alternarDezena, completarAleatoriamente, lerDezenasDigitadas } from "@/lib/dezenas";

describe("alternarDezena", () => {
  it("Marca_em_ordem_crescente", () => {
    expect(alternarDezena([10, 42], 4, 6)).toEqual([4, 10, 42]);
  });
  it("Desmarca_dezena_ja_marcada", () => {
    expect(alternarDezena([4, 10, 42], 10, 6)).toEqual([4, 42]);
  });
  it("Nao_passa_do_limite", () => {
    const cheio = [1, 2, 3, 4, 5, 6];
    expect(alternarDezena(cheio, 7, 6)).toBe(cheio);
  });
});

describe("completarAleatoriamente", () => {
  it("Completa_ate_o_limite_sem_repetir_e_mantem_as_escolhidas", () => {
    const jogo = completarAleatoriamente([4, 8], 15);
    expect(jogo).toHaveLength(15);
    expect(new Set(jogo).size).toBe(15);
    expect(jogo).toEqual(expect.arrayContaining([4, 8]));
    expect(jogo).toEqual([...jogo].sort((a, b) => a - b));
    expect(jogo.every((d) => d >= 1 && d <= 60)).toBe(true);
  });
  it("Usa_o_gerador_informado", () => {
    expect(completarAleatoriamente([], 6, () => 0)).toEqual([1, 2, 3, 4, 5, 6]);
  });
});

describe("lerDezenasDigitadas", () => {
  it("Aceita_qualquer_separador_e_ordena", () => {
    expect(lerDezenasDigitadas("42 4,8-15/16 23")).toEqual([4, 8, 15, 16, 23, 42]);
  });
  it("Ignora_fora_do_intervalo_e_repetidas", () => {
    expect(lerDezenasDigitadas("0 61 04 4 99 60")).toEqual([4, 60]);
  });
});
