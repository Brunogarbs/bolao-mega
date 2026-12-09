import type { Metadata } from "next";
import { NovoBolao } from "./NovoBolao";

export const metadata: Metadata = { title: "Novo bolão" };

export default function PaginaNovoBolao() {
  return <NovoBolao />;
}
