import type { Metadata } from "next";
import { JogosDoBolao } from "./JogosDoBolao";

export const metadata: Metadata = { title: "Jogos" };

export default function PaginaDeJogos() {
  return <JogosDoBolao />;
}
