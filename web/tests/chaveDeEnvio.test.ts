import { describe, expect, it } from "vitest";
import { chavesDeEnvio } from "@/lib/chaveDeEnvio";

describe("chavesDeEnvio", () => {
  it("Repetir_o_mesmo_conteudo_leva_a_mesma_chave", () => {
    const chaveDe = chavesDeEnvio();
    expect(chaveDe("a")).toBe(chaveDe("a"));
    expect(chaveDe("a")).toMatch(/^[0-9a-f-]{36}$/);
  });
  it("Conteudo_corrigido_ganha_outra_chave", () => {
    const chaveDe = chavesDeEnvio();
    expect(chaveDe("a")).not.toBe(chaveDe("b"));
  });
  it("Cada_tela_tem_as_proprias_chaves", () => expect(chavesDeEnvio()("a")).not.toBe(chavesDeEnvio()("a")));
});
