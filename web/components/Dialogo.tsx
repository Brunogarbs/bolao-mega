"use client";

import type { ReactNode, RefObject } from "react";

/** Moldura das janelas de confirmação. Quem usa abre com `ref.current?.showModal()` e põe o título com o id informado. */
export function Dialogo({
  ref,
  idDoTitulo,
  travado,
  className = "",
  aoFechar,
  children,
}: {
  ref: RefObject<HTMLDialogElement | null>;
  idDoTitulo: string;
  /** Enquanto a ação corre, Esc não fecha. */
  travado: boolean;
  className?: string;
  aoFechar?: () => void;
  children: ReactNode;
}) {
  return (
    <dialog
      ref={ref}
      aria-labelledby={idDoTitulo}
      onCancel={(e) => {
        if (travado) e.preventDefault();
      }}
      onClose={aoFechar}
      className={`dialogo m-auto w-[min(26rem,calc(100vw-2rem))] rounded-2xl border border-borda bg-superficie p-5 text-texto shadow-2xl ${className}`}
    >
      {children}
    </dialog>
  );
}
