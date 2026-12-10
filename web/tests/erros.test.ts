import { afterEach, describe, expect, it, vi } from "vitest";
import { api } from "@/lib/api";
import { erroDaResposta, erroQueImpede, semConexao } from "@/lib/erros";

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

describe("erroQueImpede", () => {
  it("Sem_dados_qualquer_erro_toma_a_tela", () => {
    expect(erroQueImpede(semConexao(), undefined)?.codigo).toBe("sem_conexao");
    expect(erroQueImpede(undefined, undefined)).toBeUndefined();
  });
  it("Com_dados_falha_passageira_nao_apaga_a_tela", () => {
    expect(erroQueImpede(semConexao(), [])).toBeUndefined();
    expect(erroQueImpede(erroDaResposta(503, undefined), {})).toBeUndefined();
    // null = "ainda não existe" (sem resultado, sem prêmio): também é uma tela que precisa continuar.
    expect(erroQueImpede(semConexao(), null)).toBeUndefined();
  });
  it("Quem_perdeu_o_acesso_nao_continua_vendo", () => {
    expect(erroQueImpede(erroDaResposta(404, undefined), {})?.status).toBe(404);
    expect(erroQueImpede(erroDaResposta(403, undefined), {})?.status).toBe(403);
  });
});

describe("api", () => {
  afterEach(() => vi.unstubAllGlobals());
  it("Falha_de_rede_vira_mensagem_em_portugues", async () => {
    vi.stubGlobal("fetch", () => Promise.reject(new TypeError("Failed to fetch")));
    await expect(api("pools")).rejects.toMatchObject({ codigo: "sem_conexao", message: "Sem conexão. Confira sua internet e tente de novo." });
  });
  it("Pagina_de_erro_que_nao_e_JSON_nao_vaza_para_a_tela", async () => {
    vi.stubGlobal("fetch", () => Promise.resolve(new Response("<html>", { status: 504 })));
    await expect(api("pools")).rejects.toMatchObject({ status: 504, message: "Algo deu errado no servidor. Tente de novo." });
  });
  it("Resposta_boa_ilegivel_e_erro_e_nao_sem_dados", async () => {
    vi.stubGlobal("fetch", () => Promise.resolve(new Response("<html>", { status: 200 })));
    await expect(api("pools")).rejects.toMatchObject({ status: 502 });
  });
});
