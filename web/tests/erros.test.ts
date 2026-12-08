import { describe, expect, it } from "vitest";
import { erroDaResposta } from "@/lib/erros";

describe("erroDaResposta", () => {
  it("Usa_o_detail_e_o_codigo_do_ProblemDetails", () => {
    const erro = erroDaResposta(422, { codigo: "prazo_encerrado", detail: "O prazo acabou." });
    expect(erro.codigo).toBe("prazo_encerrado");
    expect(erro.message).toBe("O prazo acabou.");
  });
  it("Traduz_erros_de_jogo", () => {
    const erro = erroDaResposta(422, { codigo: "jogo_invalido", detail: "x", erros: ["JogoRepetidoNoBolao"] });
    expect(erro.errosDeJogo).toEqual(["JogoRepetidoNoBolao"]);
    expect(erro.message).toBe("Já existe um jogo com essas dezenas neste bolão.");
  });
  it("Expoe_erros_por_campo", () => {
    const erro = erroDaResposta(400, { errors: { nome: ["Obrigatório."] } });
    expect(erro.campo("nome")).toBe("Obrigatório.");
    expect(erro.message).toBe("Confira os campos destacados.");
  });
  it("Erro_geral_do_Identity_vira_mensagem", () => {
    expect(erroDaResposta(400, { errors: { geral: ["Falhou."] } }).message).toBe("Falhou.");
  });
  it("Corpo_vazio_tem_mensagem_padrao", () => {
    expect(erroDaResposta(500, undefined).message).toMatch(/servidor/);
  });
});
