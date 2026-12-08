import type { Metadata } from "next";
import { ResumoDoBolao } from "./ResumoDoBolao";

export const metadata: Metadata = { title: "Bolão" };

export default function PaginaDoBolao() {
  return <ResumoDoBolao />;
}
