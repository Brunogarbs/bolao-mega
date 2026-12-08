"use client";

import { useApi } from "./api";
import type { Usuario } from "./tipos";

/** Usuário logado (GET /me), compartilhado pelo cache do SWR. */
export function useApiUsuario(): Usuario | undefined {
  return useApi<Usuario>("me", { revalidateOnFocus: false }).data;
}
