import type { Metadata } from "next";
import { AceitarConvite } from "./AceitarConvite";

export const metadata: Metadata = { title: "Convite" };

export default function PaginaDoConvite() {
  return <AceitarConvite />;
}
