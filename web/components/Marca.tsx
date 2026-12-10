import Link from "next/link";

/** Logo: bola verde com "M" e o nome, que some no cabeçalho de telas muito estreitas. */
export function Marca({ grande = false }: { grande?: boolean }) {
  return (
    <Link href="/" className="group inline-flex min-h-11 items-center gap-2.5" aria-label="Bolão Mega, início">
      <span
        aria-hidden
        className={`bola bola-verde transition-transform duration-500 group-hover:rotate-[360deg] ${grande ? "size-14 text-2xl" : "size-8 text-sm"}`}
      >
        M
      </span>
      <span className={`font-display font-extrabold tracking-tight ${grande ? "text-3xl" : "text-lg max-[359px]:hidden"}`}>
        bolão<span className="text-marca-700 dark:text-marca-300">mega</span>
      </span>
    </Link>
  );
}
