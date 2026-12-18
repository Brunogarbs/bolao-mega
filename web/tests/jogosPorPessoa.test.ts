import { describe, expect, it } from "vitest";
import { contarJogosPorPessoa } from "@/lib/jogosPorPessoa";

const pessoas = [
  { participacaoId: "v", nome: "Vini" },
  { participacaoId: "c", nome: "Carol" },
  // Cadastrada pelo organizador sem conta: conta igual.
  { participacaoId: "b", nome: "Bruno" },
];

describe("contarJogosPorPessoa", () => {
  it("Conta_os_jogos_e_mostra_quem_nao_jogou", () => {
    const resultado = contarJogosPorPessoa(pessoas, [{ participacaoId: "v" }, { participacaoId: "v" }, { participacaoId: "b" }]);
    expect(resultado.map((p) => [p.nome, p.jogos])).toEqual([["Bruno", 1], ["Carol", 0], ["Vini", 2]]);
  });
  it("Voce_vem_primeiro", () => {
    expect(contarJogosPorPessoa(pessoas, [], "v").map((p) => p.nome)).toEqual(["Vini", "Bruno", "Carol"]);
  });
});
