import { describe, expect, it } from "vitest";
import { lerMensagemDeEmail } from "@/lib/mensagemDeEmail";

const valida = { para: "ana@exemplo.com", assunto: "Confirme", corpo: "texto", html: "<p>oi</p>" };

describe("lerMensagemDeEmail", () => {
  it("Aceita_a_mensagem_da_Api_com_ou_sem_html", () => {
    expect(lerMensagemDeEmail(valida)).toEqual(valida);
    expect(lerMensagemDeEmail({ ...valida, html: null })?.html).toBeUndefined();
  });
  it.each([
    ["mais de um destinatário", { para: "a@x.com,b@x.com" }],
    ["destinatário com nome", { para: "Ana <a@x.com>" }],
    ["quebra de linha no assunto", { assunto: "oi\r\nBcc: b@x.com" }],
    ["corpo vazio", { corpo: "" }],
    ["corpo enorme", { corpo: "x".repeat(100_001) }],
    ["html que não é texto", { html: { path: "/etc/passwd" } }],
  ])("Recusa_%s", (_, mudanca) => expect(lerMensagemDeEmail({ ...valida, ...mudanca })).toBeNull());
  it("Recusa_o_que_nao_e_objeto", () => expect(lerMensagemDeEmail(null)).toBeNull());
});
