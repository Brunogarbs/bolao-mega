import type { Metadata } from "next";
import { FormularioDeNovaSenha } from "./FormularioDeNovaSenha";

export const metadata: Metadata = { title: "Nova senha" };

export default function PaginaRedefinirSenha() {
  return <FormularioDeNovaSenha />;
}
