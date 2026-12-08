import { formatarDezena } from "@/lib/formatos";

type Estilo = "normal" | "acerto" | "apagada";

export function Bola({ dezena, estilo = "normal", pequena = false }: { dezena: number; estilo?: Estilo; pequena?: boolean }) {
  const cores = {
    normal: "bg-marca-50 text-marca-800 border-marca-200 dark:bg-marca-900/50 dark:text-marca-100 dark:border-marca-800",
    acerto: "bg-marca-600 text-white border-marca-600",
    apagada: "bg-fundo text-suave border-borda",
  }[estilo];
  const tamanho = pequena ? "size-7 text-xs" : "size-9 text-sm";
  return (
    <span className={`tabular inline-flex shrink-0 items-center justify-center rounded-full border font-semibold ${tamanho} ${cores}`}>
      {formatarDezena(dezena)}
    </span>
  );
}

/** Dezenas de um jogo; as acertadas (se houver resultado) ficam destacadas. */
export function Dezenas({ dezenas, acertadas, pequena }: { dezenas: number[]; acertadas?: number[]; pequena?: boolean }) {
  return (
    <ul className="flex flex-wrap gap-1.5" aria-label={`Dezenas ${dezenas.map(formatarDezena).join(", ")}`}>
      {dezenas.map((d) => (
        <li key={d}>
          <Bola dezena={d} pequena={pequena} estilo={acertadas ? (acertadas.includes(d) ? "acerto" : "apagada") : "normal"} />
        </li>
      ))}
    </ul>
  );
}
