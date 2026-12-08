import type { Metadata } from "next";
import { FormularioDeCadastro } from "./FormularioDeCadastro";

export const metadata: Metadata = { title: "Criar conta" };

export default function PaginaCadastro() {
  return <FormularioDeCadastro />;
}
