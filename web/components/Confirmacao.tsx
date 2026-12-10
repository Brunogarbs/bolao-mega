"use client";

import { useId, useRef, type ReactNode } from "react";
import type { ErroDaApi } from "@/lib/erros";
import { Dialogo } from "./Dialogo";
import { Aviso, Botao } from "./ui";

/** Botão que pede confirmação em um diálogo antes de agir. `aoConfirmar` devolve true quando deu certo, e o diálogo fecha. */
export function Confirmacao({
  rotulo,
  rotuloAcessivel,
  className,
  titulo,
  children,
  acao,
  perigo = false,
  carregando,
  erro,
  aoAbrir,
  aoConfirmar,
}: {
  rotulo: string;
  rotuloAcessivel?: string;
  className?: string;
  titulo: string;
  children: ReactNode;
  acao: string;
  /** Para o que apaga algo: o botão de confirmar fica vermelho. */
  perigo?: boolean;
  carregando: boolean;
  erro: ErroDaApi | null;
  aoAbrir?: () => void;
  aoConfirmar: () => Promise<boolean>;
}) {
  const dialogo = useRef<HTMLDialogElement>(null);
  const idDoTitulo = useId();

  function abrir() {
    aoAbrir?.();
    dialogo.current?.showModal();
  }

  return (
    <>
      <Botao variante="fantasma" className={className} aria-label={rotuloAcessivel} onClick={abrir}>
        {rotulo}
      </Botao>
      <Dialogo ref={dialogo} idDoTitulo={idDoTitulo} travado={carregando}>
        <h2 id={idDoTitulo} className="text-lg font-bold break-words">
          {titulo}
        </h2>
        <p className="mt-1 text-sm text-suave">{children}</p>
        {erro && <Aviso tom="erro" className="mt-3">{erro.message}</Aviso>}
        <div className="mt-4 flex gap-2">
          <Botao variante="secundario" className="flex-1" disabled={carregando} onClick={() => dialogo.current?.close()}>
            Cancelar
          </Botao>
          <Botao
            variante={perigo ? "perigo" : "primario"}
            className="flex-1"
            carregando={carregando}
            onClick={async () => {
              if (await aoConfirmar()) dialogo.current?.close();
            }}
          >
            {acao}
          </Botao>
        </div>
      </Dialogo>
    </>
  );
}
