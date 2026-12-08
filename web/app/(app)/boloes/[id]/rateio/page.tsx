import type { Metadata } from "next";
import { RateioDoBolao } from "./RateioDoBolao";

export const metadata: Metadata = { title: "Rateio" };

export default function PaginaDeRateio() {
  return <RateioDoBolao />;
}
