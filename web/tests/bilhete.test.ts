import { describe, expect, it } from "vitest";
import { cruzarJogos, juntarLeituras, lerTextoDoBilhete, montarLinhas, valeNoConcurso } from "@/lib/bilhete";

const jogo = (id: string, ...dezenas: number[]) => ({ id, dezenas, chave: dezenas.map((d) => String(d).padStart(2, "0")).join("-") });
const A = jogo("a", 4, 8, 15, 16, 23, 42);
const B = jogo("b", 1, 12, 19, 33, 47, 60);
const C = jogo("c", 7, 11, 28, 35, 50, 58);

const BILHETE = `LOTERIAS CAIXA
MEGA-SENA
CONCURSO: 2955       1 CONCURSO
SORTEIO 31/12/2026

A 04 08 15 16 23 42
B 01 12 19 33 47 60
C 07 11 28 35 50 58

VALOR TOTAL R$ 18,00
21/12/2026 18:44:10  TERM 021345
1234-56789012345-6`;

describe("lerTextoDoBilhete", () => {
  it("Le_os_jogos_e_ignora_data_valor_e_codigo", () => {
    expect(lerTextoDoBilhete(BILHETE, 6)).toEqual({ jogos: [A.dezenas, B.dezenas, C.dezenas], concursos: { de: 2955, ate: 2955 } });
  });
  it("Jogo_com_muitas_dezenas_continua_na_linha_de_baixo", () => {
    const { jogos } = lerTextoDoBilhete("A 03 08 11 17 26\n35 41 52 60\nB 02 09 14 21 30\n38 44 51 59", 9);
    expect(jogos).toEqual([
      [3, 8, 11, 17, 26, 35, 41, 52, 60],
      [2, 9, 14, 21, 30, 38, 44, 51, 59],
    ]);
  });
  it("Sobra_de_uma_dezena_na_linha_de_baixo_entra_no_jogo", () =>
    expect(lerTextoDoBilhete("A 01 02 03 04 05 06\n07", 7).jogos).toEqual([[1, 2, 3, 4, 5, 6, 7]]));
  it("Aceita_rotulo_numerado_e_hifen", () => {
    expect(lerTextoDoBilhete("Jogo 1: 04-08-15-16-23-42\n2) 01 12 19 33 47 60", 6).jogos).toEqual([A.dezenas, B.dezenas]);
  });
  it("Letra_no_lugar_de_algarismo_e_corrigida", () => expect(lerTextoDoBilhete("C O7 l1 28 35 5p 58", 6).jogos).toEqual([C.dezenas]));
  it("Dezena_ilegivel_nao_e_inventada", () => expect(lerTextoDoBilhete("4 08 15 16 23 42", 6).jogos).toEqual([[null, 8, 15, 16, 23, 42]]));
  it("Dezena_fora_da_cartela_fica_ilegivel", () => expect(lerTextoDoBilhete("A 04 08 15 16 23 92", 6).jogos).toEqual([[4, 8, 15, 16, 23, null]]));
  it("Jogo_incompleto_nao_se_junta_com_o_seguinte", () => {
    expect(lerTextoDoBilhete("A 04 08 15 16 23\nB 01 12 19 33 47 60", 6).jogos).toEqual([[4, 8, 15, 16, 23], B.dezenas]);
  });
  it("Le_o_comprovante_do_app_da_caixa_sem_zero_a_esquerda", () => {
    const texto = "Número do Concurso Data do Concurso\n2955 31/12/2026\nApostas\nAposta A: 4 - 8 - 15 - 16 - 23 - 42\nAposta B: 1 - 12 - 19 - 33 - 47 - 60\nCódigo da Operação\n12345678901";
    expect(lerTextoDoBilhete(texto, 6)).toEqual({ jogos: [A.dezenas, B.dezenas], concursos: { de: 2955, ate: 2955 } });
  });
  it("Sem_zero_a_esquerda_tambem_continua_na_linha_de_baixo", () =>
    expect(lerTextoDoBilhete("Aposta A: 1 - 2 - 3 - 4 - 5 -\n6 - 7\nAposta B: 1 - 2 - 3 - 4 - 5 - 6 -\n8", 7).jogos).toEqual([
      [1, 2, 3, 4, 5, 6, 7],
      [1, 2, 3, 4, 5, 6, 8],
    ]));
  it("Zero_perdido_no_formato_com_zeros_fica_ilegivel", () => expect(lerTextoDoBilhete("A 4-08-15-16-23-42", 6).jogos).toEqual([[null, 8, 15, 16, 23, 42]]));
  it("Aposta_rotulada_pelo_app_nunca_some", () => {
    expect(lerTextoDoBilhete("ApostaB:1-12.19-33-47.60\nAposta C: 7 - 1128 - x5 - 50 - 58", 6).jogos).toEqual([B.dezenas, [7, null, null, 50, 58]]);
  });
  it("Letra_da_aposta_mal_lida_nao_descarta_o_jogo", () => {
    for (const rotulo of ["Aposta €:", "Aposta €C: ", "Aposta (:", "Aposta:", "Aposta 8: ", "Aposta C ", "Aposla €: ", "Aposta €"])
      expect(lerTextoDoBilhete(`${rotulo}7-11-28-35-50-58`, 6).jogos, rotulo).toEqual([C.dezenas]);
  });
  it("Apostas_no_plural_e_valor_da_aposta_nao_sao_jogos", () => expect(lerTextoDoBilhete("Apostas\nComprovante da aposta na Mega\nAposta 18,00\nApostas: 3\nAposta R$ 18,00\n123.456.789-00\n1234 | 1288 | 123456789 - 0", 6).jogos).toEqual([]));
  it("Teimosinha_vale_em_varios_concursos", () => {
    const { concursos } = lerTextoDoBilhete("CONCURSOS 2955 a 2958", 6);
    expect(concursos).toEqual({ de: 2955, ate: 2958 });
    expect(valeNoConcurso(concursos, 2957)).toBe(true);
    expect(valeNoConcurso(concursos, 2959)).toBe(false);
  });
  it("Sem_ler_o_concurso_nao_acusa_nada", () => expect(valeNoConcurso(lerTextoDoBilhete("1 CONCURSO\n1234-5678", 6).concursos, 2955)).toBe(true));
});

describe("cruzarJogos", () => {
  it("So_encontra_jogo_com_todas_as_dezenas_iguais", () => {
    const { encontrados, semPar } = cruzarJogos([[42, 23, 16, 15, 8, 4], [1, 12, 19, 33, 47, 59]], [A, B, C]);
    expect(encontrados).toEqual([A]);
    expect(semPar).toEqual([{ dezenas: [1, 12, 19, 33, 47, 59], parecido: B }]);
  });
  it("Dezena_ilegivel_nunca_marca_so_sugere", () => {
    expect(cruzarJogos([[null, 8, 15, 16, 23, 42]], [A, B])).toEqual({ encontrados: [], semPar: [{ dezenas: [null, 8, 15, 16, 23, 42], parecido: A }] });
  });
  it("Com_duas_ilegiveis_sugere_se_o_resto_bate", () => {
    expect(cruzarJogos([[null, null, 15, 16, 23, 42]], [A, B]).semPar[0].parecido).toBe(A);
    expect(cruzarJogos([[null, 9, 15, 16, 23, 42]], [A, B]).semPar[0].parecido).toBeNull();
  });
  it("Com_dois_parecidos_nao_escolhe_um", () => {
    const quaseA = jogo("d", 5, 8, 15, 16, 23, 42);
    expect(cruzarJogos([[null, 8, 15, 16, 23, 42]], [A, quaseA]).semPar[0].parecido).toBeNull();
  });
  it("Dezena_repetida_na_leitura_nao_vale_como_jogo", () => expect(cruzarJogos([[4, 4, 8, 15, 16, 23]], [A]).encontrados).toEqual([]));
});

describe("juntarLeituras", () => {
  const leitura = (...jogos: (number | null)[][]) => ({ jogos, concursos: null });
  it("Uma_leitura_completa_a_outra", () => {
    const { encontrados, semPar } = juntarLeituras([leitura(A.dezenas, [1, 12, 19, 33, 47, null]), leitura(B.dezenas)], [A, B]);
    expect(encontrados).toEqual([A, B]);
    expect(semPar).toEqual([]);
  });
  it("Jogo_que_nao_esta_no_bolao_continua_aparecendo", () => {
    const { semPar } = juntarLeituras([leitura(A.dezenas, C.dezenas), leitura(A.dezenas, C.dezenas)], [A, B]);
    expect(semPar).toEqual([{ dezenas: C.dezenas, parecido: null }]);
  });
  it("Sem_leitura_nao_quebra", () => expect(juntarLeituras([], [A])).toEqual({ encontrados: [], semPar: [], concursos: null }));
});

describe("montarLinhas", () => {
  it("Junta_os_pedacos_do_pdf_pela_posicao", () => {
    const p = (texto: string, x: number, y: number) => ({ texto, x, y, largura: texto.length * 5, altura: 10 });
    expect(montarLinhas([p("08", 40, 700), p("CONCURSO 2955", 10, 750), p("0", 20, 701), p("4", 25, 700), p("A", 5, 700)])).toBe("CONCURSO 2955\nA 04 08");
  });
});
