import Link from "next/link";
import { Suspense } from "react";
import type { CSSProperties } from "react";
import { AlternarTema } from "@/components/AlternarTema";
import { AcordarServidor } from "@/components/AvisoDeEspera";
import { Marca } from "@/components/Marca";
import { Carregando } from "@/components/ui";

// Bolas que flutuam ao fundo: dezena, posição, tamanho, cor e ritmo.
const BOLAS = [
  { n: 4, x: "8%", y: "12%", t: 56, cor: "", dur: "11s", dx: "14px", dy: "-22px" },
  { n: 23, x: "82%", y: "8%", t: 44, cor: "bola-verde", dur: "9s", dx: "-12px", dy: "18px" },
  { n: 42, x: "88%", y: "62%", t: 64, cor: "bola-ouro", dur: "13s", dx: "-18px", dy: "-14px" },
  { n: 16, x: "4%", y: "70%", t: 48, cor: "bola-verde", dur: "10s", dx: "16px", dy: "12px" },
  { n: 8, x: "70%", y: "88%", t: 36, cor: "", dur: "8s", dx: "10px", dy: "-16px" },
  { n: 60, x: "22%", y: "90%", t: 30, cor: "bola-ouro", dur: "12s", dx: "-8px", dy: "-20px" },
];

export default function LayoutPublico({ children }: LayoutProps<"/">) {
  return (
    <div className="relative flex flex-1 flex-col overflow-hidden">
      <div aria-hidden className="pointer-events-none absolute inset-0">
        {BOLAS.map((b) => (
          <span
            key={b.n}
            className={`bola flutuar absolute opacity-70 ${b.cor}`}
            style={
              {
                left: b.x,
                top: b.y,
                width: b.t,
                height: b.t,
                fontSize: b.t * 0.38,
                "--dur": b.dur,
                "--dx": b.dx,
                "--dy": b.dy,
              } as CSSProperties
            }
          >
            {b.n.toString().padStart(2, "0")}
          </span>
        ))}
      </div>
      <AcordarServidor />
      <AlternarTema className="absolute top-[calc(1rem+env(safe-area-inset-top))] right-4 z-10" />
      <main className="relative mx-auto flex w-full max-w-sm flex-1 flex-col justify-center px-4 py-12">
        <div className="surgir mb-8 flex flex-col items-center gap-2 text-center">
          <Marca grande />
          <p className="text-sm text-suave">Bolões da Mega-Sena entre amigos, sem planilha.</p>
        </div>
        <div className="surgir sombra-bilhete" style={{ "--i": 2 } as CSSProperties}>
          <div className="bilhete rounded-3xl bg-superficie px-6 pt-6 pb-7">
            <Suspense fallback={<Carregando linhas={2} />}>{children}</Suspense>
          </div>
        </div>
        <Link href="/ajuda" className="surgir mx-auto mt-4 inline-flex min-h-11 items-center gap-2 text-sm font-semibold text-marca-700 dark:text-marca-300" style={{ "--i": 3 } as CSSProperties}>
          <span aria-hidden className="bola bola-verde size-6 pl-0.5 text-[0.625rem]">▶</span>
          Como funciona? Veja o vídeo de 1 minuto
        </Link>
      </main>
    </div>
  );
}
