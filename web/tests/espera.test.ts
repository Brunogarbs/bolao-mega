import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { comEspera, DEMORA, estaDemorando } from "@/lib/espera";

beforeEach(() => void vi.useFakeTimers());
afterEach(() => void vi.useRealTimers());

describe("comEspera", () => {
  it("Avisa_so_enquanto_a_chamada_demora", async () => {
    let terminar = () => {};
    const chamada = comEspera(new Promise<void>((pronto) => (terminar = pronto)));
    await vi.advanceTimersByTimeAsync(DEMORA - 1);
    expect(estaDemorando()).toBe(false);
    await vi.advanceTimersByTimeAsync(1);
    expect(estaDemorando()).toBe(true);
    terminar();
    await chamada;
    expect(estaDemorando()).toBe(false);
  });
  it("Some_tambem_quando_a_chamada_falha", async () => {
    await expect(comEspera(Promise.reject(new Error("x")))).rejects.toThrow("x");
    await vi.advanceTimersByTimeAsync(DEMORA * 2);
    expect(estaDemorando()).toBe(false);
  });
});
