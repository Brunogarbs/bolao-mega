import type { Metadata } from "next";
import { MeusGrupos } from "./MeusGrupos";

export const metadata: Metadata = { title: "Meus grupos" };

export default function Inicio() {
  return <MeusGrupos />;
}
