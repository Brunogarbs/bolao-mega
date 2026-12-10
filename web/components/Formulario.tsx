"use client";

import { useEffect, useRef, type ComponentProps } from "react";
import type { ErroDaApi } from "@/lib/erros";

/** Formulário que, quando a Api recusa, leva a pessoa até o primeiro campo com erro (ou até o aviso, se não for de um campo). */
export function Formulario({ erro, ...props }: ComponentProps<"form"> & { erro: ErroDaApi | null }) {
  const formulario = useRef<HTMLFormElement>(null);
  // Cada envio recusado traz um erro novo, então isto roda de novo mesmo que a mensagem seja igual.
  useEffect(() => {
    if (!erro) return;
    const campo = formulario.current?.querySelector<HTMLElement>("[aria-invalid=true]");
    const alvo = campo ?? formulario.current?.querySelector<HTMLElement>("[role=alert]");
    if (!alvo) return;
    campo?.focus({ preventScroll: true });
    const semAnimacao = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    alvo.scrollIntoView({ block: "center", behavior: semAnimacao ? "auto" : "smooth" });
  }, [erro]);
  return <form ref={formulario} noValidate {...props} />;
}
