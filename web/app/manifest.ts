import type { MetadataRoute } from "next";
import { COR_DA_BARRA } from "@/lib/tema";

export default function manifest(): MetadataRoute.Manifest {
  return {
    name: "Bolão Mega",
    short_name: "Bolão Mega",
    description: "Organize bolões da Mega-Sena com os amigos.",
    lang: "pt-BR",
    start_url: "/",
    display: "standalone",
    orientation: "portrait",
    background_color: COR_DA_BARRA.claro,
    theme_color: COR_DA_BARRA.claro,
    icons: [
      { src: "/icones/192.png", sizes: "192x192", type: "image/png" },
      { src: "/icones/512.png", sizes: "512x512", type: "image/png" },
      { src: "/icones/maskable-512.png", sizes: "512x512", type: "image/png", purpose: "maskable" },
    ],
  };
}
