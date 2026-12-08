import type { Metadata } from "next";
import { MeusJogos } from "./MeusJogos";

export const metadata: Metadata = { title: "Meus jogos" };

export default function PaginaMeusJogos() {
  return <MeusJogos />;
}
