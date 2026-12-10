import type { Metadata } from "next";
import { TelaDeAviso } from "@/components/TelaDeAviso";
import { LinkBotao } from "@/components/ui";

export const metadata: Metadata = { title: "Página não encontrada" };

export default function PaginaNaoEncontrada() {
  return (
    <TelaDeAviso titulo="Página não encontrada" texto="O endereço pode estar errado ou a página não existe mais.">
      <LinkBotao href="/">Ir para o início</LinkBotao>
    </TelaDeAviso>
  );
}
