import type { Metadata, Viewport } from "next";
import { Bricolage_Grotesque, Instrument_Sans } from "next/font/google";
import { AvisoDeEspera } from "@/components/AvisoDeEspera";
import { SCRIPT_DO_TEMA } from "@/lib/tema";
import "./globals.css";

const titulo = Bricolage_Grotesque({ variable: "--font-titulo", subsets: ["latin"] });
const corpo = Instrument_Sans({ variable: "--font-corpo", subsets: ["latin"] });

export const metadata: Metadata = {
  title: { default: "Bolão Mega", template: "%s · Bolão Mega" },
  description: "Organize bolões da Mega-Sena com os amigos: jogos, pagamentos, conferência e rateio.",
  applicationName: "Bolão Mega",
  appleWebApp: { capable: true, title: "Bolão Mega", statusBarStyle: "default" },
  formatDetection: { telephone: false },
};

export const viewport: Viewport = {
  themeColor: "#f6f2e8",
  width: "device-width",
  initialScale: 1,
  viewportFit: "cover",
};

export default function RootLayout({ children }: LayoutProps<"/">) {
  return (
    // O script do tema muda a classe do <html> antes da hidratação.
    <html lang="pt-BR" className={`${titulo.variable} ${corpo.variable} h-full antialiased`} suppressHydrationWarning>
      <head>
        <script dangerouslySetInnerHTML={{ __html: SCRIPT_DO_TEMA }} />
      </head>
      <body className="min-h-full flex flex-col font-sans">{children}<AvisoDeEspera /></body>
    </html>
  );
}
