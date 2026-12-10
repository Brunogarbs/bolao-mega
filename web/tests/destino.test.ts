import { describe, expect, it } from "vitest";
import { destinoSeguro } from "@/lib/destino";

describe("destinoSeguro", () => {
  it.each(["/", "/convite/aB3_-x", "/boloes/1/jogos?pessoa=2#fim"])("Mantem_o_caminho_do_site_%s", (voltar) => expect(destinoSeguro(voltar)).toBe(voltar));
  it.each([
    null,
    "",
    "https://golpe.com",
    "//golpe.com",
    "/\t/golpe.com",
    "/\n/golpe.com",
    "\t//golpe.com",
    "/\\golpe.com",
    "\\\\golpe.com",
    "/.//golpe.com",
    "/a/..//golpe.com",
    "javascript:alert(1)",
    "https://",
  ])("Nunca_sai_do_site_com_%j", (voltar) => {
    const destino = destinoSeguro(voltar);
    expect(destino).toBe("/");
    expect(new URL(destino, "https://site.com").origin).toBe("https://site.com");
  });
});
