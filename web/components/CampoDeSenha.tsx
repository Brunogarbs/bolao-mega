"use client";

import { useState, type ComponentProps } from "react";
import { Campo } from "./ui";

/** Campo de senha com o botão de mostrar o que foi digitado. */
export function CampoDeSenha(props: Omit<ComponentProps<typeof Campo>, "type" | "dentro">) {
  const [visivel, setVisivel] = useState(false);
  return (
    <Campo
      {...props}
      type={visivel ? "text" : "password"}
      // Visível, o campo vira texto comum: sem isto o celular põe maiúscula e corrige a senha.
      autoCapitalize="none"
      autoCorrect="off"
      spellCheck={false}
      dentro={
        <button
          type="button"
          aria-label={visivel ? "Esconder senha" : "Mostrar senha"}
          aria-controls={props.id}
          disabled={props.disabled}
          onClick={() => setVisivel((v) => !v)}
          className="absolute inset-y-0 right-0 flex w-11 items-center justify-center rounded-xl text-suave -outline-offset-2 hover:text-texto"
        >
          <svg aria-hidden viewBox="0 0 24 24" className="size-5" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
            <path d="M2 12s3.5-7 10-7 10 7 10 7-3.5 7-10 7S2 12 2 12z" />
            <circle cx="12" cy="12" r="3" />
            {visivel && <path d="M4 3l16 18" />}
          </svg>
        </button>
      }
    />
  );
}
