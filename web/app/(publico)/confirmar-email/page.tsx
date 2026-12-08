import type { Metadata } from "next";
import { ConfirmacaoDeEmail } from "./ConfirmacaoDeEmail";

export const metadata: Metadata = { title: "Confirmar e-mail" };

export default function PaginaConfirmarEmail() {
  return <ConfirmacaoDeEmail />;
}
