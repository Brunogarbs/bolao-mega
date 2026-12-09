import type { Metadata } from "next";
import { BuscarBoloes } from "./BuscarBoloes";

export const metadata: Metadata = { title: "Buscar bolão" };

export default function PaginaDeBusca() {
  return <BuscarBoloes />;
}
