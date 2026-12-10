import { describe, expect, it } from "vitest";
import { apostasSimples, combinacoes } from "@/lib/combinatoria";
import { digitarMoeda, formatarCodigo, formatarDezena, formatarMoeda, tempoRestante } from "@/lib/formatos";

it("Codigo_do_bolao_sai_em_dois_blocos", () => {
  expect(formatarCodigo("4F9A12BC")).toBe("4F9A-12BC");
});

describe("digitarMoeda", () => {
  it.each([
    ["5", 0.05],
    ["R$ 0,050", 0.5],
    ["R$ 123,456", 1234.56],
    ["1.234,56", 1234.56],
    ["0", 0],
  ])("Digita_%s", (texto, esperado) => {
    expect(digitarMoeda(texto, null)).toBe(esperado);
  });
  it("Tecla_a_tecla_forma_o_valor", () => {
    let valor: number | null = null;
    for (const tecla of "123456") valor = digitarMoeda((valor === null ? "" : formatarMoeda(valor)) + tecla, valor);
    expect(valor).toBe(1234.56);
  });
  it("Apagar_tudo_esvazia_o_campo", () => {
    let valor: number | null = 1.5;
    for (let i = 0; i < 4 && valor !== null; i++) valor = digitarMoeda(formatarMoeda(valor).slice(0, -1), valor);
    expect(valor).toBeNull();
  });
  it("Letras_sao_ignoradas", () => {
    expect(digitarMoeda("abc", null)).toBeNull();
  });
  it("Nao_passa_do_limite_do_banco", () => {
    expect(digitarMoeda("9".repeat(20), null)).toBe(9_999_999_999.99);
    expect(digitarMoeda("R$ 1.000.000.000,00", null)).toBe(1_000_000_000);
  });
});

describe("tempoRestante", () => {
  it("Separa_dias_horas_minutos_e_segundos", () => {
    const agora = Date.parse("2026-12-09T12:00:00Z");
    expect(tempoRestante("2026-12-11T15:04:05Z", agora)).toEqual({ dias: 2, horas: 3, minutos: 4, segundos: 5 });
  });
  it("Prazo_vencido_e_null", () => {
    expect(tempoRestante("2026-12-09T12:00:00Z", Date.parse("2026-12-09T12:00:00Z"))).toBeNull();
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
