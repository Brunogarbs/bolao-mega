"use client";

import type { ErroDaApi } from "@/lib/erros";
import { Aviso, Botao, LinkBotao } from "./ui";

/** Erro ao carregar uma página: 404 vira "não encontrado" (a Api não revela o que não é seu). */
export function ErroAoCarregar({ erro, tentarDeNovo }: { erro: ErroDaApi; tentarDeNovo?: () => void }) {
  if (erro.status === 404)
    return (
      <div className="flex flex-col items-center gap-4 py-12 text-center">
        <p className="font-medium">Não encontramos o que você procura.</p>
        <p className="text-sm text-suave">Pode ser que o link esteja errado ou que você não faça parte deste grupo.</p>
        <LinkBotao href="/" variante="secundario">
          Ir para meus grupos
        </LinkBotao>
      </div>
    );
  return (
    <div className="flex flex-col gap-3 py-6">
      <Aviso tom="erro">{erro.message}</Aviso>
      {tentarDeNovo && (
        <Botao variante="secundario" onClick={tentarDeNovo}>
          Tentar de novo
        </Botao>
      )}
    </div>
  );
}
