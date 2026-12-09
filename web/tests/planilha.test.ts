import { describe, expect, it } from "vitest";
import { donosIniciais, jogosParaGravar, modeloDePlanilha } from "@/lib/planilha";
import type { PreviaDaPlanilha } from "@/lib/tipos";

const previa = (parcial: Partial<PreviaDaPlanilha>): PreviaDaPlanilha => ({
  abas: ["CSV"],
  aba: 0,
  colunas: [],
  colunasDasDezenas: [1],
  colunaDaPessoa: 0,
  jogos: [],
  pessoas: [],
  ...parcial,
});
const jogo = (linha: number, pessoa: string | null, dezenas: number[], erros: string[] = []) => ({ linha, pessoa, dezenas, texto: "", erros });

describe("planilha de jogos", () => {
  it("usa a sugestão da Api e deixa de fora quem não foi reconhecido", () => {
    const p = previa({ pessoas: [{ nome: "Ana", jogos: 1, participacaoId: "p-ana" }, { nome: "Zé", jogos: 1, participacaoId: null }] });
    expect(donosIniciais(p, "eu")).toEqual({ Ana: "p-ana", Zé: "" });
  });

  it("planilha sem nomes vai para quem importa, mas linha sem nome em planilha com nomes não", () => {
    const pessoas = [{ nome: null, jogos: 2, participacaoId: null }];
    expect(donosIniciais(previa({ colunaDaPessoa: null, pessoas }), "eu")).toEqual({ "": "eu" });
    expect(donosIniciais(previa({ colunaDaPessoa: null, pessoas }), null)).toEqual({ "": "" });
    expect(donosIniciais(previa({ pessoas }), "eu")).toEqual({ "": "" });
  });

  it("só grava jogo sem erro, com dono e sem repetir", () => {
    const p = previa({
      jogos: [
        jogo(2, "Ana", [1, 2, 3, 4, 5, 6]),
        jogo(3, "Beto", [6, 5, 4, 3, 2, 1], ["JogoRepetidoNaPlanilha"]),
        jogo(4, "Beto", [1, 2], ["QuantidadeDeDezenasDiferenteDaModalidade"]),
      ],
    });
    expect(jogosParaGravar(p, { Ana: "a", Beto: "b" }).map((j) => j.linha)).toEqual([2]);
    // Sem a Ana, o jogo do Beto deixa de ser repetido.
    expect(jogosParaGravar(p, { Ana: "", Beto: "b" })).toEqual([{ linha: 3, participacaoId: "b", dezenas: [6, 5, 4, 3, 2, 1] }]);
  });

  it("modelo abre no Excel em português e não deixa nome virar fórmula", () => {
    expect(modeloDePlanilha(["João", "=1+1", "A;B"], 6)).toBe("﻿Nome;D1;D2;D3;D4;D5;D6\r\nJoão;;;;;;\r\n'=1+1;;;;;;\r\n\"A;B\";;;;;;\r\n");
  });
});
