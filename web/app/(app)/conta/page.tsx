import type { Metadata } from "next";
import { MinhaConta } from "./MinhaConta";

export const metadata: Metadata = { title: "Minha conta" };

export default function PaginaConta() {
  return <MinhaConta />;
}
