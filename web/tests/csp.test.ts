import { describe, expect, it } from "vitest";
import { politicaDeConteudo } from "@/lib/csp";

describe("politicaDeConteudo", () => {
  it("Em_producao_so_o_proprio_site_e_sem_eval", () => {
    const csp = politicaDeConteudo(false);
    expect(csp).not.toContain("unsafe-eval");
    expect(csp).not.toMatch(/https?:|ws:|\*/);
    for (const regra of ["default-src 'self'", "connect-src 'self'", "object-src 'none'", "base-uri 'self'", "form-action 'self'", "frame-ancestors 'none'"])
      expect(csp.split("; ")).toContain(regra);
  });
  it("So_o_leitor_de_bilhetes_pode_usar_wasm", () => {
    expect(politicaDeConteudo(false)).not.toContain("wasm");
    expect(politicaDeConteudo(false, true)).toContain("'wasm-unsafe-eval'");
    expect(politicaDeConteudo(false, true)).not.toContain("'unsafe-eval'");
  });
  it("Em_desenvolvimento_libera_o_que_o_next_dev_precisa", () => expect(politicaDeConteudo(true)).toContain("'unsafe-eval'"));
});
