"use client";

import type { ErroDaApi } from "@/lib/erros";
import { Aviso, Botao, LinkBotao } from "./ui";

/** A tela continua com os últimos dados enquanto a atualização falha. Fica logo abaixo do cabeçalho, sem empurrar o conteúdo. */
export function SemAtualizar({ erro, tentarDeNovo }: { erro: ErroDaApi | undefined; tentarDeNovo: () => void }) {
  if (!erro) return null;
  return (
    <div className="pointer-events-none fixed inset-x-0 top-[calc(4.25rem+env(safe-area-inset-top))] z-10 flex justify-center px-4">
      <div
        role="status"
        className="surgir pointer-events-auto flex max-w-sm items-center gap-2 rounded-2xl border border-ouro-400 bg-superficie py-1 pr-1 pl-4 text-sm shadow-xl shadow-black/15"
      >
        <p>{erro.codigo === "sem_conexao" ? "Sem conexão." : "Não deu para atualizar."} Mostrando os últimos dados.</p>
        <Botao variante="fantasma" className="shrink-0 px-3" onClick={tentarDeNovo}>
          Atualizar
        </Botao>
      </div>
    </div>
  );
}

/** Erro ao carregar uma página: 404 vira "não encontrado" (a Api não revela o que não é seu). */
export function ErroAoCarregar({ erro, tentarDeNovo }: { erro: ErroDaApi; tentarDeNovo?: () => void }) {
  if (erro.status === 404)
    return (
      <div className="flex flex-col items-center gap-4 py-12 text-center">
        <p className="font-medium">Não encontramos o que você procura.</p>
        <p className="text-sm text-suave">Pode ser que o link esteja errado ou que você não faça parte deste bolão.</p>
        <LinkBotao href="/" variante="secundario">
          Ir para meus bolões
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
