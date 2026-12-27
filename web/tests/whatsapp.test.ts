import { describe, expect, it } from "vitest";
import { linkDosFaltantes } from "@/lib/whatsapp";

const bolao = { nome: "Bolão da firma & cia", loteria: "MegaDaVirada", concurso: 2955 } as const;
const jogo = (numero: number, participacaoId: string, autorNome: string) => ({ numero, participacaoId, autorNome, dezenas: [4, 8, 15, 16, 23, 42] });
const textoDe = (link: string) => new URL(link).searchParams.get("text")!;

describe("linkDosFaltantes", () => {
  it("Lista_os_jogos_agrupados_por_pessoa", () => {
    const link = linkDosFaltantes(bolao, [jogo(1, "a", "Ana"), jogo(2, "b", "Beto"), jogo(3, "a", "Ana")]);
    expect(link).toMatch(/^https:\/\/wa\.me\/\?text=/);
    expect(textoDe(link)).toBe(
      "*Bolão da firma & cia*\nMega da Virada, concurso 2955\nFalta apostar 3 jogos:\n\n*Ana*\nJogo 1: 04 08 15 16 23 42\nJogo 3: 04 08 15 16 23 42\n\n*Beto*\nJogo 2: 04 08 15 16 23 42",
    );
  });
  it("Um_jogo_so_fica_no_singular", () => expect(textoDe(linkDosFaltantes(bolao, [jogo(1, "a", "Ana")]))).toContain("Falta apostar 1 jogo:"));
  it("Pessoas_com_o_mesmo_nome_nao_se_misturam", () =>
    expect(textoDe(linkDosFaltantes(bolao, [jogo(1, "a", "Ana"), jogo(2, "b", "Ana")])).match(/\*Ana\*/g)).toHaveLength(2));
  it("Lista_enorme_e_cortada_dizendo_quantos_ficaram_de_fora", () => {
    const link = linkDosFaltantes(bolao, Array.from({ length: 2000 }, (_, i) => jogo(i + 1, `p${i % 40}`, `Pessoa ${i % 40}`)));
    expect(link.length).toBeLessThanOrEqual(6000);
    const texto = textoDe(link);
    const listados = texto.match(/^Jogo /gm)!.length;
    expect(listados).toBeGreaterThan(50);
    expect(texto).toContain(`E mais ${2000 - listados} jogos`);
  });
});
