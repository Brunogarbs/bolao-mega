import { describe, expect, it } from "vitest";
import { codigoDoConvite } from "@/lib/convite";

describe("codigoDoConvite", () => {
  it("Le_o_codigo_do_caminho_do_convite", () => expect(codigoDoConvite("/convite/aB3_-x")).toBe("aB3_-x"));
  it.each([null, "/", "/boloes/1", "/convite/", "/convite/a/b", "//outro.site/convite/abc", "/convite/a?x=1"])("Ignora_%s", (voltar) =>
    expect(codigoDoConvite(voltar)).toBeUndefined(),
  );
});
