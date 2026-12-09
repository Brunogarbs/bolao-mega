import { describe, expect, it } from "vitest";
import { contarJogosPorPessoa } from "@/lib/jogosPorPessoa";

const pessoas = [
  { usuarioId: "v", nome: "Vini" },
  { usuarioId: "c", nome: "Carol" },
  { usuarioId: "b", nome: "Bruno" },
];

describe("contarJogosPorPessoa", () => {
  it("Conta_os_jogos_e_mostra_quem_nao_jogou", () => {
    const resultado = contarJogosPorPessoa(pessoas, [{ autorId: "v" }, { autorId: "v" }, { autorId: "b" }]);
    expect(resultado.map((p) => [p.nome, p.jogos])).toEqual([["Bruno", 1], ["Carol", 0], ["Vini", 2]]);
  });
  it("Voce_vem_primeiro", () => {
    expect(contarJogosPorPessoa(pessoas, [], "v").map((p) => p.nome)).toEqual(["Vini", "Bruno", "Carol"]);
  });
});
