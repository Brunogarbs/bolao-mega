"use client";

import { useState, type ChangeEvent } from "react";
import { api } from "@/lib/api";
import { mensagemDeErroDeJogo } from "@/lib/erros";
import { plural } from "@/lib/formatos";
import { chaveDaPessoa, donosIniciais, jogosParaGravar, modeloDePlanilha, temProblema, type Donos } from "@/lib/planilha";
import { podeOrganizar, type Bolao, type JogoDaPlanilha, type JogoGravado, type PreviaDaPlanilha } from "@/lib/tipos";
import { useEnvio } from "@/lib/useEnvio";
import { CartaoRecolhivel } from "@/components/CartaoRecolhivel";
import { Dezenas } from "@/components/dezenas";
import { Aviso, Botao } from "@/components/ui";

const SEM_COLUNA = -1;
const MAXIMO_NA_TELA = 60;
/** O mesmo limite da Api. */
const MAIOR_PLANILHA = 2 * 1024 * 1024;
const CLASSE_DO_SELECT =
  "min-h-11 w-full min-w-0 rounded-xl border border-contorno bg-superficie px-3 text-base outline-none focus:border-marca-500 disabled:opacity-60";

interface Escolha {
  aba?: number;
  colunasDasDezenas?: number[];
  colunaDaPessoa?: number;
}

/** Ler jogos de um .xlsx ou .csv: a Api descobre as colunas, a pessoa confere e só então grava. */
export function ImportarPlanilha({ bolao, aoImportar }: { bolao: Bolao; aoImportar: () => Promise<unknown> }) {
  return (
    <CartaoRecolhivel titulo="Importar de uma planilha">
      <Importador bolao={bolao} aoImportar={aoImportar} />
    </CartaoRecolhivel>
  );
}

function Importador({ bolao, aoImportar }: { bolao: Bolao; aoImportar: () => Promise<unknown> }) {
  const [arquivo, setArquivo] = useState<File | null>(null);
  const [previa, setPrevia] = useState<PreviaDaPlanilha | null>(null);
  const [donos, setDonos] = useState<Donos>({});
  const [resumo, setResumo] = useState<{ gravados: number; recusados: JogoGravado[] } | null>(null);
  const leitura = useEnvio();
  const gravacao = useEnvio();

  async function ler(novo: File, escolha: Escolha = {}) {
    const corpo = new FormData();
    corpo.set("arquivo", novo);
    if (escolha.aba !== undefined) corpo.set("aba", String(escolha.aba));
    if (escolha.colunasDasDezenas) corpo.set("colunasDasDezenas", escolha.colunasDasDezenas.join(","));
    if (escolha.colunaDaPessoa !== undefined) corpo.set("colunaDaPessoa", String(escolha.colunaDaPessoa));

    const lida = await leitura.enviar(async () => {
      // Arquivo grande demais nem chega à Api: a conexão é cortada no meio e o erro não diria o motivo.
      if (novo.size > MAIOR_PLANILHA) throw new Error("O arquivo deve ter no máximo 2 MB.");
      return api<PreviaDaPlanilha>(`pools/${bolao.id}/games/spreadsheet`, "POST", corpo);
    });
    if (!lida) return;
    setPrevia(lida);
    setDonos(donosIniciais(lida, bolao.minhaParticipacaoId));
  }

  function escolherArquivo(e: ChangeEvent<HTMLInputElement>) {
    const novo = e.target.files?.[0];
    // Limpa para poder escolher de novo o mesmo arquivo depois de corrigir no Excel.
    e.target.value = "";
    if (!novo) return;
    setArquivo(novo);
    setPrevia(null);
    setResumo(null);
    gravacao.limparErro();
    void ler(novo);
  }

  /** Troca uma coluna mantendo as outras escolhas da prévia. */
  function reler(mudanca: Escolha) {
    if (!arquivo || !previa) return;
    void ler(arquivo, {
      aba: previa.aba,
      colunasDasDezenas: previa.colunasDasDezenas.length > 0 ? previa.colunasDasDezenas : undefined,
      colunaDaPessoa: previa.colunaDaPessoa ?? SEM_COLUNA,
      ...mudanca,
    });
  }

  const prontos = previa ? jogosParaGravar(previa, donos) : [];

  async function gravar() {
    const itens = await gravacao.enviar(() => api<JogoGravado[]>(`pools/${bolao.id}/games/batch`, "POST", { jogos: prontos }));
    if (!itens) return;
    setResumo({ gravados: itens.filter((i) => i.jogoId).length, recusados: itens.filter((i) => !i.jogoId) });
    setPrevia(null);
    setArquivo(null);
    await aoImportar();
  }

  function baixarModelo() {
    const nomes = podeOrganizar(bolao.meuPapel)
      ? bolao.participantes.map((p) => p.nome)
      : bolao.participantes.filter((p) => p.participacaoId === bolao.minhaParticipacaoId).map((p) => p.nome);
    const url = URL.createObjectURL(new Blob([modeloDePlanilha(nomes, bolao.dezenasPorJogo)], { type: "text/csv;charset=utf-8" }));
    const link = document.createElement("a");
    link.href = url;
    link.download = "modelo-de-jogos.csv";
    link.click();
    setTimeout(() => URL.revokeObjectURL(url), 1000);
  }

  const erroDeLeitura = leitura.erro && (leitura.erro.campo("arquivo") ?? leitura.erro.campo("colunasDasDezenas") ?? leitura.erro.message);

  return (
    <div className="flex flex-col gap-4">
      <p className="text-sm text-suave">
        Aceita .xlsx e .csv em qualquer formato: uma coluna por dezena ou o jogo inteiro em uma célula (01-02-03, 1,2,3, 1 2 3…). Nada é gravado
        antes de você conferir.
      </p>
      <div className="flex flex-wrap items-center gap-2">
        <label className="relative inline-flex min-h-11 cursor-pointer items-center justify-center rounded-xl border border-borda-forte bg-superficie px-4 text-sm font-semibold transition-colors focus-within:outline-2 focus-within:outline-offset-2 focus-within:outline-marca-500 hover:border-marca-500">
          <input type="file" accept=".xlsx,.csv,.txt" className="absolute inset-0 cursor-pointer opacity-0" onChange={escolherArquivo} disabled={leitura.carregando || gravacao.carregando} />
          {arquivo ? "Trocar arquivo" : "Escolher arquivo"}
        </label>
        <Botao variante="fantasma" onClick={baixarModelo}>
          Baixar um modelo
        </Botao>
      </div>
      {arquivo && <p className="truncate text-sm font-semibold">{arquivo.name}</p>}
      {leitura.carregando && !previa && <p role="status" className="text-sm text-suave">Lendo a planilha…</p>}
      {erroDeLeitura && <Aviso tom="erro">{erroDeLeitura}</Aviso>}
      {resumo && <Resumo {...resumo} />}

      {previa && (
        <>
          <EscolhaDasColunas key={`${previa.aba}:${previa.colunasDasDezenas.join()}`} previa={previa} ocupado={leitura.carregando} aoMudar={reler} aoTrocarAba={(aba) => arquivo && void ler(arquivo, { aba })} />
          {previa.jogos.length === 0 ? (
            <Aviso tom="alerta">Não encontrei jogos aqui. Marque acima as colunas onde estão as dezenas{previa.abas.length > 1 ? " ou escolha outra aba" : ""}.</Aviso>
          ) : (
            <>
              <DonosDosJogos bolao={bolao} previa={previa} donos={donos} aoMudar={setDonos} />
              <JogosLidos previa={previa} prontos={prontos.length} />
              {gravacao.erro && <Aviso tom="erro">{gravacao.erro.message}</Aviso>}
              <Botao disabled={prontos.length === 0 || leitura.carregando} carregando={gravacao.carregando} onClick={gravar}>
                Importar {prontos.length > 0 ? plural(prontos.length, "jogo", "jogos") : "jogos"}
              </Botao>
            </>
          )}
        </>
      )}
    </div>
  );
}

function Resumo({ gravados, recusados }: { gravados: number; recusados: JogoGravado[] }) {
  return (
    <Aviso tom={recusados.length > 0 ? "alerta" : "sucesso"}>
      {gravados === 0 ? "Nenhum jogo foi importado." : `${plural(gravados, "jogo importado", "jogos importados")}!`}
      {recusados.length > 0 && (
        <ul className="mt-1 list-inside list-disc">
          {recusados.map((r) => (
            <li key={r.linha}>
              Linha {r.linha}: {r.erros.map(mensagemDeErroDeJogo).join(" ")}
            </li>
          ))}
        </ul>
      )}
    </Aviso>
  );
}

function EscolhaDasColunas({ previa, ocupado, aoMudar, aoTrocarAba }: { previa: PreviaDaPlanilha; ocupado: boolean; aoMudar: (e: Escolha) => void; aoTrocarAba: (aba: number) => void }) {
  const [marcadas, setMarcadas] = useState(previa.colunasDasDezenas);
  const mudou = marcadas.join() !== previa.colunasDasDezenas.join();
  const alternar = (indice: number) => setMarcadas((m) => (m.includes(indice) ? m.filter((x) => x !== indice) : [...m, indice].sort((a, b) => a - b)));

  return (
    <div className="flex flex-col gap-3 rounded-xl border border-borda bg-superficie-2 p-3">
      {previa.abas.length > 1 && (
        <label className="flex flex-col gap-1.5 text-sm font-semibold">
          Aba da planilha
          <select className={CLASSE_DO_SELECT} value={previa.aba} disabled={ocupado} onChange={(e) => aoTrocarAba(Number(e.target.value))}>
            {previa.abas.map((nome, i) => (
              <option key={i} value={i}>
                {nome}
              </option>
            ))}
          </select>
        </label>
      )}
      <fieldset disabled={ocupado} className="flex flex-col gap-1.5">
        <legend className="mb-1.5 text-sm font-semibold">Onde estão as dezenas</legend>
        <div className="flex flex-wrap gap-1.5">
          {previa.colunas.map((c) => (
            <button
              key={c.indice}
              type="button"
              aria-pressed={marcadas.includes(c.indice)}
              title={c.exemplo ? `Ex.: ${c.exemplo}` : undefined}
              onClick={() => alternar(c.indice)}
              className={`min-h-11 max-w-40 truncate rounded-xl border px-3 text-sm font-semibold transition-colors focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-marca-500 ${
                marcadas.includes(c.indice) ? "border-marca-600 bg-marca-600 text-white" : "border-borda-forte bg-superficie text-suave hover:border-marca-500"
              }`}
            >
              {c.letra} · {c.titulo ?? c.exemplo}
            </button>
          ))}
        </div>
        {mudou && (
          <Botao variante="secundario" className="mt-1 self-start" disabled={marcadas.length === 0} carregando={ocupado} onClick={() => aoMudar({ colunasDasDezenas: marcadas })}>
            Ler de novo com essas colunas
          </Botao>
        )}
      </fieldset>
      <label className="flex flex-col gap-1.5 text-sm font-semibold">
        Quem fez o jogo
        <select
          className={CLASSE_DO_SELECT}
          value={previa.colunaDaPessoa ?? SEM_COLUNA}
          disabled={ocupado || previa.colunasDasDezenas.length === 0}
          onChange={(e) => aoMudar({ colunaDaPessoa: Number(e.target.value) })}
        >
          <option value={SEM_COLUNA}>A planilha não diz</option>
          {previa.colunas.map((c) => (
            <option key={c.indice} value={c.indice}>
              Coluna {c.letra} · {c.titulo ?? c.exemplo}
            </option>
          ))}
        </select>
      </label>
    </div>
  );
}

/** Liga cada nome da planilha a um participante. Quem não organiza só pode trazer os próprios jogos. */
function DonosDosJogos({ bolao, previa, donos, aoMudar }: { bolao: Bolao; previa: PreviaDaPlanilha; donos: Donos; aoMudar: (d: Donos) => void }) {
  const opcoes = podeOrganizar(bolao.meuPapel) ? bolao.participantes : bolao.participantes.filter((p) => p.participacaoId === bolao.minhaParticipacaoId);
  return (
    <div>
      <h3 className="mb-1 text-sm font-semibold">De quem são os jogos</h3>
      <ul className="flex flex-col divide-y divide-borda">
        {previa.pessoas.map((p) => {
          const chave = chaveDaPessoa(p.nome);
          return (
            <li key={chave}>
              <label className="grid grid-cols-2 items-center gap-3 py-2 text-sm">
                <span className="min-w-0">
                  <span className="block truncate font-semibold">{p.nome ?? (previa.colunaDaPessoa === null ? "Todos os jogos" : "Sem nome")}</span>
                  <span className="text-xs text-suave">{plural(p.jogos, "linha", "linhas")}</span>
                </span>
                <select className={CLASSE_DO_SELECT} value={donos[chave] ?? ""} onChange={(e) => aoMudar({ ...donos, [chave]: e.target.value })}>
                  <option value="">Não importar</option>
                  {opcoes.map((o) => (
                    <option key={o.participacaoId} value={o.participacaoId}>
                      {o.nome}
                    </option>
                  ))}
                </select>
              </label>
            </li>
          );
        })}
      </ul>
    </div>
  );
}

function JogosLidos({ previa, prontos }: { previa: PreviaDaPlanilha; prontos: number }) {
  const comProblema = previa.jogos.filter(temProblema);
  const semProblema = previa.jogos.filter((j) => !temProblema(j));
  const visiveis = [...comProblema, ...semProblema].slice(0, MAXIMO_NA_TELA);
  const escondidos = previa.jogos.length - visiveis.length;
  return (
    <div>
      <h3 className="text-sm font-semibold">Confira os jogos</h3>
      <p role="status" className="mb-1 text-sm text-suave">
        {plural(prontos, "jogo pronto", "jogos prontos")} para importar
        {comProblema.length > 0 && `, ${comProblema.length} com problema (${comProblema.length > 1 ? "ficam" : "fica"} de fora)`}.
      </p>
      <ul className="max-h-96 divide-y divide-borda overflow-y-auto">
        {visiveis.map((j) => (
          <LinhaLida key={j.linha} jogo={j} />
        ))}
      </ul>
      {escondidos > 0 && <p className="pt-2 text-sm text-suave">E mais {plural(escondidos, "jogo", "jogos")} sem problema.</p>}
    </div>
  );
}

function LinhaLida({ jogo }: { jogo: JogoDaPlanilha }) {
  return (
    <li className="flex flex-col gap-1.5 py-2.5">
      <span className="text-xs text-suave">
        Linha {jogo.linha}
        {jogo.pessoa && ` · ${jogo.pessoa}`}
      </span>
      {temProblema(jogo) ? (
        <>
          <span className="truncate text-sm font-semibold">{jogo.texto}</span>
          <span className="text-sm text-red-700 dark:text-red-300">{jogo.erros.map(mensagemDeErroDeJogo).join(" ")}</span>
        </>
      ) : (
        <Dezenas dezenas={[...jogo.dezenas].sort((a, b) => a - b)} pequena />
      )}
    </li>
  );
}
