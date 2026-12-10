"use client";

import { useEffect } from "react";
import { TelaDeAviso } from "@/components/TelaDeAviso";
import { Botao, LinkBotao } from "@/components/ui";

/** Falha inesperada ao desenhar uma página. Erros da Api não passam por aqui: cada tela mostra o seu. */
export default function ErroInesperado({ error, retry }: { error: unknown; retry: () => void }) {
  useEffect(() => {
    console.error(error);
  }, [error]);
  return (
    <TelaDeAviso titulo="Algo deu errado" texto="A página não abriu como deveria. Tente de novo. Se continuar, avise quem organiza o bolão.">
      <Botao onClick={retry}>Tentar de novo</Botao>
      <LinkBotao href="/" variante="secundario">
        Ir para o início
      </LinkBotao>
    </TelaDeAviso>
  );
}
