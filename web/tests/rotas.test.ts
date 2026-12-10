import { describe, expect, it } from "vitest";
import { ehLoginDireto } from "@/lib/rotas";

describe("ehLoginDireto", () => {
  it.each(["auth/login", "Auth/Login", "AUTH/LOGIN", "auth/login/", "auth/./login", "pools/../auth/login"])("Barra_%s", (rota) => expect(ehLoginDireto(rota)).toBe(true));
  it.each(["auth/register", "pools", "auth/login-historico", "pools/auth/login"])("Deixa_passar_%s", (rota) => expect(ehLoginDireto(rota)).toBe(false));
});
