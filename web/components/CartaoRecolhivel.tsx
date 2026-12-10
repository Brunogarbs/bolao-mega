"use client";

import { useState, type ReactNode } from "react";
import { Botao, Cartao, TituloDoCartao } from "./ui";

/** Cartão que mostra só o título até a pessoa abrir. O conteúdo só existe (e só busca dados) enquanto está aberto. */
export function CartaoRecolhivel({
  titulo,
  abrir = "Abrir",
  abertoNoInicio = false,
  children,
}: {
  titulo: string;
  abrir?: string;
  abertoNoInicio?: boolean;
  children: ReactNode;
}) {
  const [aberto, setAberto] = useState(abertoNoInicio);
  return (
    <Cartao>
      <div className={aberto ? "" : "-mb-3"}>
        <TituloDoCartao
          acao={
            <Botao variante="fantasma" className="px-2 text-sm" onClick={() => setAberto((a) => !a)} aria-expanded={aberto} aria-label={`${aberto ? "Fechar" : abrir}: ${titulo}`}>
              {aberto ? "Fechar" : abrir}
            </Botao>
          }
        >
          {titulo}
        </TituloDoCartao>
      </div>
      {aberto && children}
    </Cartao>
  );
}
