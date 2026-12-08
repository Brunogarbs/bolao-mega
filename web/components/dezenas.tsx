import type { CSSProperties } from "react";
import { formatarDezena } from "@/lib/formatos";

type Estilo = "normal" | "acerto" | "apagada" | "ouro";

const CLASSES: Record<Estilo, string> = {
  normal: "",
  acerto: "bola-verde",
  apagada: "bola-apagada",
  ouro: "bola-ouro",
};

export function Bola({
  dezena,
  estilo = "normal",
  pequena = false,
  animacao,
  indice = 0,
}: {
  dezena: number;
  estilo?: Estilo;
  pequena?: boolean;
  /** "sorteio" faz as bolas caírem uma a uma; "surgir" só aparece. */
  animacao?: "sorteio" | "surgir";
  indice?: number;
}) {
  const tamanho = pequena ? "size-7 text-[11px]" : "size-9 text-sm";
  return (
    <span
      style={{ "--i": indice } as CSSProperties}
      className={`bola tabular shrink-0 hover:-translate-y-0.5 ${tamanho} ${CLASSES[estilo]} ${animacao ?? ""}`}
    >
      {formatarDezena(dezena)}
    </span>
  );
}

/** Dezenas de um jogo; as acertadas (se houver resultado) ficam destacadas. */
export function Dezenas({
  dezenas,
  acertadas,
  pequena,
  animacao,
  estilo,
}: {
  dezenas: number[];
  acertadas?: number[];
  pequena?: boolean;
  animacao?: "sorteio" | "surgir";
  estilo?: Estilo;
}) {
  return (
    <ul className="flex flex-wrap gap-1.5" aria-label={`Dezenas ${dezenas.map(formatarDezena).join(", ")}`}>
      {dezenas.map((d, i) => (
        <li key={d}>
          <Bola
            dezena={d}
            pequena={pequena}
            animacao={animacao}
            indice={i}
            estilo={estilo ?? (acertadas ? (acertadas.includes(d) ? "acerto" : "apagada") : "normal")}
          />
        </li>
      ))}
    </ul>
  );
}
