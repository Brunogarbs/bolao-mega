import type { Metadata } from "next";
import { FormularioDeBolao } from "./FormularioDeBolao";

export const metadata: Metadata = { title: "Novo bolão" };

export default function PaginaNovoBolao() {
  return <FormularioDeBolao />;
}
