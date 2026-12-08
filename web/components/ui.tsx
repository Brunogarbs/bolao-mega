import Link from "next/link";
import type { ComponentProps, ReactNode } from "react";

type Variante = "primario" | "secundario" | "perigo" | "fantasma";

const VARIANTES: Record<Variante, string> = {
  primario: "bg-marca-600 text-white hover:bg-marca-700 disabled:bg-marca-600/50",
  secundario: "border border-borda bg-superficie hover:bg-fundo disabled:opacity-50",
  perigo: "bg-red-600 text-white hover:bg-red-700 disabled:bg-red-600/50",
  fantasma: "text-marca-700 hover:bg-marca-50 dark:text-marca-200 dark:hover:bg-marca-900/40 disabled:opacity-50",
};

const BASE_DO_BOTAO =
  "inline-flex min-h-11 items-center justify-center gap-2 rounded-xl px-4 text-sm font-semibold transition-colors focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-marca-500 disabled:cursor-not-allowed";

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
  return (
    <span
      aria-hidden
      className={`${className} inline-block animate-spin rounded-full border-2 border-current border-r-transparent`}
    />
  );
}

export function Carregando({ texto = "Carregando…" }: { texto?: string }) {
  return (
    <div role="status" className="flex items-center justify-center gap-3 py-12 text-suave">
      <Girando className="size-5" />
      <span className="text-sm">{texto}</span>
    </div>
  );
}

export function Cartao({ className = "", children, ...props }: ComponentProps<"section">) {
  return (
    <section {...props} className={`rounded-2xl border border-borda bg-superficie p-4 shadow-sm ${className}`}>
      {children}
    </section>
  );
}

export function TituloDoCartao({ children, acao }: { children: ReactNode; acao?: ReactNode }) {
  return (
    <div className="mb-3 flex items-center justify-between gap-3">
      <h2 className="text-base font-semibold">{children}</h2>
      {acao}
    </div>
  );
}

type Tom = "erro" | "sucesso" | "info" | "alerta";

const TONS: Record<Tom, string> = {
  erro: "border-red-200 bg-red-50 text-red-800 dark:border-red-900 dark:bg-red-950/50 dark:text-red-200",
  sucesso: "border-marca-200 bg-marca-50 text-marca-800 dark:border-marca-800 dark:bg-marca-900/40 dark:text-marca-100",
  info: "border-sky-200 bg-sky-50 text-sky-900 dark:border-sky-900 dark:bg-sky-950/50 dark:text-sky-100",
  alerta: "border-amber-200 bg-amber-50 text-amber-900 dark:border-amber-900 dark:bg-amber-950/50 dark:text-amber-100",
};

export function Aviso({ tom = "info", children, className = "" }: { tom?: Tom; children: ReactNode; className?: string }) {
  return (
    <div role={tom === "erro" ? "alert" : "status"} className={`rounded-xl border px-3 py-2.5 text-sm ${TONS[tom]} ${className}`}>
      {children}
    </div>
  );
}

export function Etiqueta({ tom = "neutro", children }: { tom?: "neutro" | "verde" | "amarelo" | "vermelho"; children: ReactNode }) {
  const cores = {
    neutro: "bg-fundo text-suave border-borda",
    verde: "bg-marca-50 text-marca-700 border-marca-200 dark:bg-marca-900/40 dark:text-marca-200 dark:border-marca-800",
    amarelo: "bg-amber-50 text-amber-800 border-amber-200 dark:bg-amber-950/50 dark:text-amber-200 dark:border-amber-900",
    vermelho: "bg-red-50 text-red-700 border-red-200 dark:bg-red-950/50 dark:text-red-200 dark:border-red-900",
  }[tom];
  return <span className={`inline-flex items-center rounded-full border px-2 py-0.5 text-xs font-medium ${cores}`}>{children}</span>;
}

export function Campo({
  rotulo,
  erro,
  ajuda,
  id,
  className = "",
  ...props
}: ComponentProps<"input"> & { rotulo: string; erro?: string; ajuda?: ReactNode; id: string }) {
  const idDaDescricao = erro ? `${id}-erro` : ajuda ? `${id}-ajuda` : undefined;
  return (
    <div className={`flex flex-col gap-1.5 ${className}`}>
      <label htmlFor={id} className="text-sm font-medium">
        {rotulo}
      </label>
      <input
        id={id}
        name={id}
        aria-invalid={erro ? true : undefined}
        aria-describedby={idDaDescricao}
        {...props}
        className="min-h-11 rounded-xl border border-borda bg-superficie px-3 text-base outline-none transition-colors placeholder:text-suave/70 focus:border-marca-500 focus:ring-2 focus:ring-marca-500/30 aria-invalid:border-red-500"
      />
      {erro ? (
        <p id={`${id}-erro`} className="text-sm text-red-600 dark:text-red-400">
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
    <div className="rounded-2xl border border-dashed border-borda px-4 py-8 text-center">
      <p className="font-medium">{titulo}</p>
      {children && <div className="mt-1 text-sm text-suave">{children}</div>}
    </div>
  );
}

export function Linha({ rotulo, children, forte = false }: { rotulo: ReactNode; children: ReactNode; forte?: boolean }) {
  return (
    <div className={`flex items-baseline justify-between gap-3 py-1.5 text-sm ${forte ? "font-semibold" : ""}`}>
      <dt className={forte ? "" : "text-suave"}>{rotulo}</dt>
      <dd className="tabular text-right">{children}</dd>
    </div>
  );
}
