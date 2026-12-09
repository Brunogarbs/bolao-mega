"use client";

import type { ComponentProps } from "react";
import { digitarMoeda, formatarMoeda } from "@/lib/formatos";
import { Campo } from "./ui";

/** Campo em reais com máscara: os dígitos entram pelos centavos ("123456" vira "R$ 1.234,56"). */
export function CampoMoeda({
  valor,
  aoMudar,
  ...props
}: Omit<ComponentProps<typeof Campo>, "value" | "onChange" | "type" | "inputMode"> & {
  valor: number | null;
  aoMudar: (valor: number | null) => void;
}) {
  return (
    <Campo
      placeholder="R$ 0,00"
      autoComplete="off"
      {...props}
      inputMode="numeric"
      value={valor === null ? "" : formatarMoeda(valor)}
      onChange={(e) => aoMudar(digitarMoeda(e.target.value, valor))}
    />
  );
}
