"use client";

import { useState } from "react";
import { api, useApi } from "@/lib/api";
import { formatarDezena, NOMES_DAS_LOTERIAS, plural } from "@/lib/formatos";
import type { Bolao, ItemImportado, MeuJogo } from "@/lib/tipos";
import { useEnvio } from "@/lib/useEnvio";
import { Dezenas } from "@/components/dezenas";
import { ErroAoCarregar } from "@/components/Erro";
import { Aviso, Botao, Carregando, Cartao, TituloDoCartao } from "@/components/ui";

/** Repetir jogos de outros bolões (ex.: os mesmos números do concurso anterior). */
export function ImportarJogos({ bolao, aoImportar }: { bolao: Bolao; aoImportar: () => Promise<unknown> }) {
  const [aberto, setAberto] = useState(false);
  return (
    <Cartao>
      <TituloDoCartao
        acao={
          <Botao variante="fantasma" className="px-2 text-sm" onClick={() => setAberto((a) => !a)} aria-expanded={aberto}>
            {aberto ? "Fechar" : "Escolher"}
          </Botao>
        }
      >
        Repetir jogos de outros bolões
      </TituloDoCartao>
      {aberto && <ListaParaImportar bolao={bolao} aoImportar={aoImportar} />}
    </Cartao>
  );
}

function ListaParaImportar({ bolao, aoImportar }: { bolao: Bolao; aoImportar: () => Promise<unknown> }) {
  const { data: meusJogos, error, mutate } = useApi<MeuJogo[]>("me/games");
  const [selecionados, setSelecionados] = useState<string[]>([]);
  const [resumo, setResumo] = useState<string | null>(null);
  const { carregando, erro, enviar } = useEnvio();

  if (!meusJogos && error) return <ErroAoCarregar erro={error} tentarDeNovo={() => mutate()} />;
  if (!meusJogos) return <Carregando />;
  // Um bolão só aceita jogos de um tamanho: os de outro nem aparecem.
  const deOutrosBoloes = meusJogos.filter((j) => j.bolaoId !== bolao.id && j.dezenas.length === bolao.dezenasPorJogo);
  if (deOutrosBoloes.length === 0) return <p className="text-sm text-suave">Você não tem jogos de {bolao.dezenasPorJogo} dezenas em outros bolões.</p>;

  const alternar = (id: string) => setSelecionados((s) => (s.includes(id) ? s.filter((x) => x !== id) : [...s, id]));

  async function importar() {
    const itens = await enviar(() => api<ItemImportado[]>(`pools/${bolao.id}/games/import`, "POST", { jogoIds: selecionados }));
    if (!itens) return;
    const conta = (s: ItemImportado["situacao"]) => itens.filter((i) => i.situacao === s).length;
    const partes = [
      conta("importado") && plural(conta("importado"), "importado", "importados"),
      conta("outro_tamanho") && `${conta("outro_tamanho")} de outro tamanho (ficou de fora)`,
      conta("repetido") && `${conta("repetido")} já existia${conta("repetido") > 1 ? "m" : ""} no bolão`,
      conta("nao_encontrado") && `${conta("nao_encontrado")} não encontrado${conta("nao_encontrado") > 1 ? "s" : ""}`,
    ].filter(Boolean);
    setResumo(partes.join(", ") + ".");
    setSelecionados([]);
    await aoImportar();
  }

  return (
    <div className="flex flex-col gap-3">
      <ul className="flex max-h-80 flex-col divide-y divide-borda overflow-y-auto">
        {deOutrosBoloes.map((j) => (
          <li key={j.jogoId}>
            <label className="flex cursor-pointer items-start gap-3 py-2.5">
              <input
                type="checkbox"
                aria-label={`Jogo ${j.numero} de ${j.bolaoNome}: ${j.dezenas.map(formatarDezena).join(" ")}`}
                className="mt-1 size-5 accent-marca-600" checked={selecionados.includes(j.jogoId)} onChange={() => alternar(j.jogoId)} />
              <span className="flex min-w-0 flex-col gap-1.5">
                <span className="text-xs text-suave">
                  {j.bolaoNome} · {NOMES_DAS_LOTERIAS[j.loteria]} {j.concurso} · jogo {j.numero}
                </span>
                <Dezenas dezenas={j.dezenas} pequena />
              </span>
            </label>
          </li>
        ))}
      </ul>
      {erro && <Aviso tom="erro">{erro.message}</Aviso>}
      {resumo && <Aviso tom="sucesso">{resumo}</Aviso>}
      <Botao disabled={selecionados.length === 0} carregando={carregando} onClick={importar}>
        Importar {selecionados.length > 0 ? plural(selecionados.length, "jogo", "jogos") : "jogos"}
      </Botao>
    </div>
  );
}
