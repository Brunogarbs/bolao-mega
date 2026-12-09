import type { Metadata } from "next";
import { EditarBolao } from "./EditarBolao";

export const metadata: Metadata = { title: "Editar bolão" };

export default function PaginaEditarBolao() {
  return <EditarBolao />;
}
