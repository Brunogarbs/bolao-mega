import Link from "next/link";
import type { ComponentProps, CSSProperties, ReactNode } from "react";

type Variante = "primario" | "secundario" | "perigo" | "fantasma";

const VARIANTES: Record<Variante, string> = {
  primario:
    "lustro bg-marca-600 text-white shadow-[inset_0_-3px_0_rgb(0_0_0/0.18),0_1px_2px_rgb(0_0_0/0.1)] hover:bg-marca-500 hover:shadow-[inset_0_-3px_0_rgb(0_0_0/0.18),0_6px_16px_-4px_rgb(17_131_74/0.55)] active:translate-y-px active:shadow-[inset_0_-1px_0_rgb(0_0_0/0.18)] disabled:bg-marca-600/50 disabled:shadow-none",
  secundario:
    "border border-borda-forte bg-superficie text-texto shadow-[inset_0_-2px_0_var(--borda)] hover:-translate-y-px hover:border-marca-500 hover:text-marca-700 dark:hover:text-marca-200 active:translate-y-0 disabled:opacity-50 disabled:hover:translate-y-0",
  perigo: "bg-red-600 text-white shadow-[inset_0_-3px_0_rgb(0_0_0/0.2)] hover:bg-red-500 active:translate-y-px disabled:bg-red-600/50",
  fantasma: "text-marca-700 hover:bg-marca-50 dark:text-marca-300 dark:hover:bg-marca-900/40 disabled:opacity-50",
};

const BASE_DO_BOTAO =
  "relative inline-flex min-h-11 select-none items-center justify-center gap-2 rounded-xl px-4 text-sm font-semibold transition-all duration-200 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-marca-500 disabled:cursor-not-allowed";

export function Botao({
  variante = "primario",
  carregando = false,
  className = "",
  children,
  disabled,
  ...props
}: ComponentProps<"button"> & { variante?: Variante; carregando?: boolean }) {
  return (
    <button
      type="button"
      {...props}
      aria-busy={carregando || undefined}
      disabled={disabled || carregando}
      className={`${BASE_DO_BOTAO} ${VARIANTES[variante]} ${className}`}
    >
      {carregando && <Girando />}
      {children}
    </button>
  );
}

export function LinkBotao({
  variante = "primario",
  className = "",
  ...props
}: ComponentProps<typeof Link> & { variante?: Variante }) {
  return <Link {...props} className={`${BASE_DO_BOTAO} ${VARIANTES[variante]} ${className}`} />;
}

export function Girando({ className = "size-4" }: { className?: string }) {
  return <span aria-hidden className={`${className} inline-block animate-spin rounded-full border-2 border-current border-r-transparent`} />;
}

/** Esqueleto com brilho enquanto os dados chegam. */
export function Carregando({ texto = "Carregando…", linhas = 3 }: { texto?: string; linhas?: number }) {
  return (
    <div role="status" aria-label={texto} className="flex flex-col gap-3 py-2">
      <div className="esqueleto h-7 w-1/2 rounded-lg" />
      {Array.from({ length: linhas }, (_, i) => (
        <div key={i} className="esqueleto h-24 rounded-2xl" style={{ animationDelay: `${i * 120}ms` }} />
      ))}
      <span className="sr-only">{texto}</span>
    </div>
  );
}

export function Cartao({ className = "", children, style, indice, ...props }: ComponentProps<"section"> & { indice?: number }) {
  return (
    <section
      {...props}
      style={{ ...style, ...(indice !== undefined ? ({ "--i": indice } as CSSProperties) : {}) }}
      className={`surgir rounded-2xl border border-borda bg-superficie p-4 shadow-[0_1px_0_var(--borda),0_8px_24px_-16px_rgb(var(--sombra)/0.25)] ${className}`}
    >
      {children}
    </section>
  );
}

export function TituloDoCartao({ children, acao }: { children: ReactNode; acao?: ReactNode }) {
  return (
    <div className="mb-3 flex items-center justify-between gap-3">
      <h2 className="text-base font-bold">{children}</h2>
      {acao}
    </div>
  );
}

type Tom = "erro" | "sucesso" | "info" | "alerta";

const TONS: Record<Tom, { caixa: string; icone: string }> = {
  erro: { caixa: "border-red-200 bg-red-50 text-red-800 dark:border-red-900/70 dark:bg-red-950/40 dark:text-red-200", icone: "!" },
  sucesso: { caixa: "border-marca-200 bg-marca-50 text-marca-800 dark:border-marca-800 dark:bg-marca-900/30 dark:text-marca-100", icone: "✓" },
  info: { caixa: "border-borda bg-superficie-2 text-texto", icone: "i" },
  alerta: { caixa: "border-ouro-300 bg-ouro-100 text-amber-900 dark:border-ouro-600/50 dark:bg-ouro-600/10 dark:text-ouro-300", icone: "!" },
};

export function Aviso({ tom = "info", children, className = "" }: { tom?: Tom; children: ReactNode; className?: string }) {
  const { caixa, icone } = TONS[tom];
  return (
    <div role={tom === "erro" ? "alert" : "status"} className={`surgir flex gap-2.5 rounded-xl border px-3 py-2.5 text-sm ${caixa} ${className}`}>
      <span aria-hidden className="mt-px inline-flex size-5 shrink-0 items-center justify-center rounded-full bg-current/10 text-xs font-bold">
        {icone}
      </span>
      <div className="min-w-0 flex-1">{children}</div>
    </div>
  );
}

export function Etiqueta({ tom = "neutro", children }: { tom?: "neutro" | "verde" | "amarelo" | "vermelho"; children: ReactNode }) {
  const cores = {
    neutro: "bg-superficie-2 text-suave border-borda",
    verde: "bg-marca-50 text-marca-700 border-marca-200 dark:bg-marca-900/40 dark:text-marca-200 dark:border-marca-800",
    amarelo: "bg-ouro-100 text-amber-900 border-ouro-300 dark:bg-ouro-600/15 dark:text-ouro-300 dark:border-ouro-600/40",
    vermelho: "bg-red-50 text-red-700 border-red-200 dark:bg-red-950/50 dark:text-red-200 dark:border-red-900",
  }[tom];
  return (
    <span className={`inline-flex items-center gap-1 whitespace-nowrap rounded-full border px-2 py-0.5 text-xs font-semibold ${cores}`}>
      {tom === "verde" && <span aria-hidden className="size-1.5 rounded-full bg-current" />}
      {children}
    </span>
  );
}

export function Campo({
  rotulo,
  erro,
  ajuda,
  id,
  dentro,
  className = "",
  ...props
}: ComponentProps<"input"> & {
  rotulo: string;
  erro?: string;
  ajuda?: ReactNode;
  id: string;
  /** Botão sobre o canto direito do campo. */
  dentro?: ReactNode;
}) {
  const idDaDescricao = erro ? `${id}-erro` : ajuda ? `${id}-ajuda` : undefined;
  return (
    <div className={`flex flex-col gap-1.5 ${className}`}>
      <label htmlFor={id} className="text-sm font-semibold">
        {rotulo}
      </label>
      <div className="relative">
        <input
          id={id}
          name={id}
          aria-invalid={erro ? true : undefined}
          aria-describedby={idDaDescricao}
          {...props}
          className={`min-h-11 w-full rounded-xl border border-contorno bg-superficie pl-3 text-base ${dentro ? "pr-11" : "pr-3"} shadow-[inset_0_2px_0_var(--superficie-2)] outline-none transition-[border-color,box-shadow] duration-200 placeholder:text-suave/90 hover:border-suave disabled:opacity-60 focus:border-marca-500 focus:shadow-[0_0_0_4px_rgb(31_157_91/0.15)] aria-invalid:border-red-500 aria-invalid:focus:shadow-[0_0_0_4px_rgb(239_68_68/0.15)]`}
        />
        {dentro}
      </div>
      {erro ? (
        <p id={`${id}-erro`} className="surgir text-sm text-red-600 dark:text-red-400">
          {erro}
        </p>
      ) : ajuda ? (
        <p id={`${id}-ajuda`} className="text-sm text-suave">
          {ajuda}
        </p>
      ) : null}
    </div>
  );
}

export function Vazio({ titulo, children }: { titulo: string; children?: ReactNode }) {
  return (
    <div className="surgir flex flex-col items-center rounded-2xl border border-dashed border-borda-forte px-4 py-8 text-center">
      <div aria-hidden className="mb-3 flex -space-x-2">
        {[7, 21, 42].map((n, i) => (
          <span key={n} className={`bola size-9 text-sm ${i === 1 ? "bola-verde -translate-y-1.5" : ""}`}>
            {n.toString().padStart(2, "0")}
          </span>
        ))}
      </div>
      <p className="font-display font-bold">{titulo}</p>
      {children && <div className="mt-1 max-w-xs text-sm text-suave">{children}</div>}
    </div>
  );
}

export function Linha({ rotulo, children, forte = false }: { rotulo: ReactNode; children: ReactNode; forte?: boolean }) {
  return (
    <div className={`flex items-baseline justify-between gap-3 py-2 text-sm ${forte ? "font-bold" : ""}`}>
      <dt className={forte ? "" : "text-suave"}>{rotulo}</dt>
      <dd className="tabular text-right">{children}</dd>
    </div>
  );
}
