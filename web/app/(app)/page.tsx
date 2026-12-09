import type { Metadata } from "next";
import { MeusBoloes } from "./MeusBoloes";

export const metadata: Metadata = { title: "Meus bolões" };

export default function Inicio() {
  return <MeusBoloes />;
}
