import { describe, expect, it } from "vitest";
import { acharRepetidos, conteudoDe, type BilheteLido } from "@/lib/bilhetesRepetidos";

const [A, B, C] = ["04-08-15-16-23-42", "01-12-19-33-47-60", "07-11-28-35-50-58"];
const bilhete = (nome: string, chaves: string[], resto: Partial<BilheteLido> = {}): BilheteLido => ({ nome, chaves, concursos: { de: 2955, ate: 2955 }, incompleto: false, ...resto });

describe("acharRepetidos", () => {
  it("Copias_do_mesmo_comprovante_apontam_para_o_primeiro", () =>
    expect(acharRepetidos([bilhete("1", [A]), bilhete("2", [B]), bilhete("3", [A]), bilhete("4", [A])])).toEqual([
      { nome: "3", original: "1", inteiro: true, chaves: [A] },
      { nome: "4", original: "1", inteiro: true, chaves: [A] },
    ]));
  it("Compara_com_os_anexados_antes_mas_so_avisa_dos_novos", () =>
    expect(acharRepetidos([bilhete("3", [B])], [bilhete("1", [B]), bilhete("2", [B])])).toEqual([{ nome: "3", original: "1", inteiro: true, chaves: [B] }]));
  it("So_alguns_jogos_repetidos_nao_e_o_mesmo_comprovante", () =>
    expect(acharRepetidos([bilhete("1", [A]), bilhete("2", [B]), bilhete("3", [A, B, C])])).toEqual([
      { nome: "3", original: "1", inteiro: false, chaves: [A] },
      { nome: "3", original: "2", inteiro: false, chaves: [B] },
    ]));
  it("Com_dezena_ilegivel_nao_diz_que_e_o_mesmo", () =>
    expect(acharRepetidos([bilhete("1", [A]), bilhete("2", [A], { incompleto: true })])[0].inteiro).toBe(false));
  it("Outro_concurso_e_outra_aposta", () => {
    expect(acharRepetidos([bilhete("1", [A]), bilhete("2", [A], { concursos: { de: 2956, ate: 2956 } })])).toEqual([]);
    expect(acharRepetidos([bilhete("1", [A]), bilhete("2", [A], { concursos: null })])).toHaveLength(1);
  });
  it("Bilhete_sem_leitura_nao_repete_ninguem", () => expect(acharRepetidos([bilhete("1", []), bilhete("2", [])])).toEqual([]));
});

describe("conteudoDe", () => {
  it("Junta_os_jogos_do_bolao_e_os_de_fora", () =>
    expect(conteudoDe({ encontrados: [{ chave: A }], semPar: [{ dezenas: [60, 1, 12, 19, 33, 47], parecido: null }, { dezenas: [1, null, 3, 4, 5, 6], parecido: null }], concursos: null })).toEqual({
      chaves: [A, B],
      concursos: null,
      incompleto: true,
    }));
});
