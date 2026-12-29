import { describe, expect, it } from "vitest";
import { lerTextoDoBilhete } from "@/lib/bilhete";

const comprovante = (numeros: string) => `Loterias
Comprovante de Aposta Mega da Virada
Nome: FULANO DE TAL CPF: 000.000.000-00
Data da aposta: 29/12/2026 Subcanal da compra: IOS
Hora da aposta: 12:34:01 Data da compra: 29/12/2026
Modalidade: Mega da Virada Concurso: 2955
Teimosinha: Não Data do sorteio: 31/12/2026
Surpresinha: Não Código E. Lotérico: 01.234567-0
Seus Números:
${numeros}
Validade do prêmio: 90 dias
0800 726 0101 4004 0104 0800 104 0104 0800 726 0207
Página: 1 de 1`;
const jogo = [4, 8, 15, 16, 23, 42];

describe("comprovante das Loterias Online", () => {
  it.each([
    ["com_barras", "04 | 08 | 15 | 16 | 23 | 42"],
    ["com_barras_coladas", "04|08|15|16|23|42"],
    ["quebrado_em_duas_linhas", "04 | 08 | 15 | 16 | 23 |\n42"],
    ["quebrado_com_a_barra_na_linha_de_baixo", "04 | 08 | 15 | 16\n| 23 | 42"],
    ["com_a_barra_lida_como_letra", "04 | 08 I 15 l 16 1 23 | 42"],
    ["com_a_barra_lida_como_colchete_ou_parentese", "04]08|15](|16)23] 42"],
  ])("Le_as_dezenas_%s", (_, numeros) => {
    expect(lerTextoDoBilhete(comprovante(numeros), 6)).toEqual({ jogos: [jogo], concursos: { de: 2955, ate: 2955 } });
  });
  it("Le_varios_jogos", () => expect(lerTextoDoBilhete(comprovante("04 | 08 | 15 | 16 | 23 | 42\n01 | 12 | 19 | 33 | 47 | 60"), 6).jogos).toEqual([jogo, [1, 12, 19, 33, 47, 60]]));
  it("Barra_no_lugar_do_algarismo_1_continua_sendo_1", () => expect(lerTextoDoBilhete("04 08 |5 |6 23 42", 6).jogos).toEqual([jogo]));
});
