import type { Metadata } from "next";
import { ConferenciaDoBolao } from "./ConferenciaDoBolao";

export const metadata: Metadata = { title: "Conferência" };

export default function PaginaDeConferencia() {
  return <ConferenciaDoBolao />;
}
