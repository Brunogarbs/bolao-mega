import type { Metadata } from "next";
import { DetalheDoGrupo } from "./DetalheDoGrupo";

export const metadata: Metadata = { title: "Grupo" };

export default function PaginaDoGrupo() {
  return <DetalheDoGrupo />;
}
