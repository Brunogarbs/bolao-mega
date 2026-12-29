"use client";

import { useEffect, useId, useRef, useState, type ReactNode } from "react";
import { useSWRConfig } from "swr";
import { api } from "@/lib/api";
import { valeNoConcurso, type JogoSemPar } from "@/lib/bilhete";
import { acharRepetidos, conteudoDe, type BilheteLido, type ConteudoDoBilhete, type Repeticao } from "@/lib/bilhetesRepetidos";
import { mensagemDe } from "@/lib/erros";
import { formatarDezena, plural } from "@/lib/formatos";
import type { LeituraDoBilhete } from "@/lib/leitorDeBilhete";
import type { Bolao, Jogo } from "@/lib/tipos";
import { useEnvio } from "@/lib/useEnvio";
import { CompartilharJogos } from "@/components/CompartilharJogos";
import { Dialogo } from "@/components/Dialogo";
import { Aviso, Botao } from "@/components/ui";

export interface ArquivoParaLer {
  id: string;
  /** Como a pessoa o acha na lista. */
  nome: string;
  /** Só é baixado na vez dele. */
  baixar: () => Promise<Blob>;
}

export interface PedidoDeConferencia {
  arquivos: ArquivoParaLer[];
  /** Já estavam anexados: só servem para avisar que um dos novos é repetido. */
  anteriores: ArquivoParaLer[];
  /** São todos os bilhetes do bolão: dá para dizer também o que está marcado e não apareceu em nenhum. */
  todos: boolean;
}

interface Resumo {
  jogos: Jogo[];
  /** Achados com todas as dezenas iguais. */
  encontrados: Jogo[];
  parecidos: { jogo: Jogo; lido: JogoSemPar<Jogo>["dezenas"] }[];
  foraDoBolao: number[][];
  /** Com dezena ilegível e sem um jogo do bolão que combine. */
  incompletos: JogoSemPar<Jogo>["dezenas"][];
  /** Bilhetes de que não saiu nenhum jogo, pela posição (1 = primeiro). */
  semLeitura: number[];
  outrosConcursos: number[];
}

const escrever = (dezenas: (number | null)[]) => dezenas.map((d) => (d === null ? "??" : formatarDezena(d))).join(" ");

/** Lê os bilhetes no aparelho, mostra quais jogos do bolão estão neles e marca (ou desmarca) como apostados os que a pessoa escolher. */
export function ConferirBilhetes({
  bolao,
  pedido,
  lidos,
  aoFechar,
  aoMarcar,
}: {
  bolao: Bolao;
  pedido: PedidoDeConferencia;
  /** O que já foi lido de cada bilhete enquanto a tela está aberta, para não ler de novo só para comparar. */
  lidos: Map<string, ConteudoDoBilhete>;
  aoFechar: () => void;
  aoMarcar: (quantos: number) => void;
}) {
  const dialogo = useRef<HTMLDialogElement>(null);
  const idDoTitulo = useId();
  const [lendo, setLendo] = useState(1);
  const [resumo, setResumo] = useState<Resumo | null>(null);
  const [repetidos, setRepetidos] = useState<Repeticao[]>([]);
  const [comparacao, setComparacao] = useState<"nenhuma" | "falhou" | { feitos: number; total: number }>("nenhuma");
  const [falha, setFalha] = useState<string | null>(null);
  const [escolhidos, setEscolhidos] = useState<ReadonlySet<string>>(new Set());
  const [paraDesmarcar, setParaDesmarcar] = useState<ReadonlySet<string>>(new Set());
  const [desmarcados, setDesmarcados] = useState(0);
  const { carregando: marcando, erro, enviar } = useEnvio();
  const desmarcacao = useEnvio();
  const carregando = marcando || desmarcacao.carregando;
  const { mutate } = useSWRConfig();
  const { id, dezenasPorJogo, concurso } = bolao;

  useEffect(() => {
    let cancelado = false;
    const janela = dialogo.current;
    if (!janela?.open) janela?.showModal();

    async function ler() {
      // Direto da Api, e não do cache: alguém pode ter mexido nos jogos enquanto a tela estava aberta.
      const jogos = await api<Jogo[]>(`pools/${id}/games`);
      const { ArquivoIlegivel, criarLeitor } = await import("@/lib/leitorDeBilhete");
      const leitor = criarLeitor(jogos, dezenasPorJogo);
      const lerUm = async ({ id: bilheteId, baixar }: ArquivoParaLer) => {
        const arquivo = await baixar();
        // Um arquivo que não abre não impede os outros; falha da rede ou do próprio leitor, sim.
        const leitura = await leitor.ler(arquivo).catch((e) => {
          if (e instanceof ArquivoIlegivel) return null;
          throw e;
        });
        lidos.set(bilheteId, leitura ? conteudoDe(leitura) : { chaves: [], concursos: null, incompleto: true });
        return leitura;
      };
      const paraComparar = (a: ArquivoParaLer): BilheteLido => ({ nome: a.nome, ...lidos.get(a.id)! });
      try {
        const leituras: (LeituraDoBilhete | null)[] = [];
        for (const [i, arquivo] of pedido.arquivos.entries()) {
          if (cancelado) return;
          setLendo(i + 1);
          leituras.push(await lerUm(arquivo));
        }
        if (cancelado) return;
        const { resumo, marcar } = resumir(jogos, leituras, concurso);
        setResumo(resumo);
        setEscolhidos(new Set(marcar));

        // Os anteriores vêm depois, com o resultado já na tela: ler todos pode demorar.
        const novos = pedido.arquivos.map(paraComparar);
        setRepetidos(acharRepetidos(novos));
        const total = pedido.anteriores.length;
        try {
          for (const [i, anterior] of pedido.anteriores.entries()) {
            if (cancelado) return;
            setComparacao({ feitos: i, total });
            if (!lidos.has(anterior.id)) await lerUm(anterior);
          }
          if (cancelado) return;
          setRepetidos(acharRepetidos(novos, pedido.anteriores.map(paraComparar)));
          setComparacao("nenhuma");
        } catch {
          if (!cancelado) setComparacao("falhou");
        }
      } finally {
        await leitor.encerrar();
      }
    }

    ler().catch((e) => {
      if (!cancelado) setFalha(mensagemDe(e));
    });
    return () => {
      cancelado = true;
    };
  }, [id, dezenasPorJogo, concurso, pedido, lidos]);

  const alternar = (jogoId: string) => setEscolhidos((atuais) => comOuSem(atuais, jogoId));

  /** Não fecha a janela: os desmarcados passam para a lista do que falta apostar. */
  async function desmarcar() {
    const jogoIds = [...paraDesmarcar];
    const ok = await desmarcacao.enviar(async () => {
      await api(`pools/${id}/games/played`, "PUT", { jogoIds, apostado: false });
      return true;
    });
    if (!ok) return;
    void mutate(`pools/${id}/games`);
    setResumo((r) => r && { ...r, jogos: r.jogos.map((j) => (jogoIds.includes(j.id) ? { ...j, apostadoEm: null } : j)) });
    setDesmarcados((total) => total + jogoIds.length);
    setParaDesmarcar(new Set());
  }

  async function marcar() {
    const jogoIds = [...escolhidos];
    const ok = await enviar(async () => {
      await api(`pools/${id}/games/played`, "PUT", { jogoIds, apostado: true });
      return true;
    });
    if (!ok) return;
    void mutate(`pools/${id}/games`);
    aoMarcar(jogoIds.length);
    dialogo.current?.close();
  }

  return (
    <Dialogo ref={dialogo} idDoTitulo={idDoTitulo} travado={carregando} aoFechar={aoFechar} className="max-h-[85dvh] overflow-y-auto">
      <h2 id={idDoTitulo} className="text-lg font-bold">
        Jogos lidos {pedido.todos ? "nos bilhetes" : "no bilhete"}
      </h2>
      {falha ? (
        <Aviso tom="erro" className="mt-3">
          Não foi possível ler: {falha} Os bilhetes continuam anexados; você pode marcar os jogos na aba Jogos.
        </Aviso>
      ) : !resumo ? (
        <div className="mt-3" role="status">
          <p className="text-sm">
            Lendo {pedido.arquivos.length > 1 ? `o bilhete ${lendo} de ${pedido.arquivos.length}` : "o bilhete"}…
          </p>
          <p className="mt-1 text-xs text-suave">Na primeira vez demora um pouco mais. A leitura é feita no seu aparelho.</p>
          <div className="esqueleto mt-3 h-24 rounded-xl" />
        </div>
      ) : (
        <>
          <Repetidos repetidos={repetidos} comparacao={comparacao} />
          <ResumoDaLeitura resumo={resumo} todos={pedido.todos} bolao={bolao} escolhidos={escolhidos} alternar={alternar} travado={carregando}>
            {(semBilhete) => (
              <>
                {desmarcados > 0 && <Aviso tom="sucesso">{plural(desmarcados, "jogo desmarcado", "jogos desmarcados")}.</Aviso>}
                {semBilhete.length > 0 && (
                  <Grupo
                    titulo={`Marcados, mas não achei no bilhete (${semBilhete.length})`}
                    ajuda="Podem ter sido apostados em um bilhete que não foi anexado ou não deu para ler. Selecione só os que não foram apostados."
                  >
                    {semBilhete.map((j) => (
                      <Opcao key={j.id} jogo={j} marcado={paraDesmarcar.has(j.id)} travado={carregando} aoAlternar={() => setParaDesmarcar((atuais) => comOuSem(atuais, j.id))} />
                    ))}
                  </Grupo>
                )}
                {desmarcacao.erro && <Aviso tom="erro">{desmarcacao.erro.message}</Aviso>}
                {paraDesmarcar.size > 0 && (
                  <Botao variante="secundario" carregando={desmarcacao.carregando} disabled={marcando} onClick={desmarcar}>
                    Desmarcar {plural(paraDesmarcar.size, "jogo", "jogos")}
                  </Botao>
                )}
              </>
            )}
          </ResumoDaLeitura>
        </>
      )}
      {erro && <Aviso tom="erro" className="mt-3">{erro.message}</Aviso>}
      <div className="mt-4 flex gap-2">
        <Botao variante="secundario" className="flex-1" disabled={carregando} onClick={() => dialogo.current?.close()}>
          {resumo && escolhidos.size > 0 ? "Agora não" : "Fechar"}
        </Botao>
        {resumo && escolhidos.size > 0 && (
          <Botao className="flex-1" carregando={marcando} disabled={desmarcacao.carregando} onClick={marcar}>
            Marcar {plural(escolhidos.size, "jogo", "jogos")}
          </Botao>
        )}
      </div>
    </Dialogo>
  );
}

function Repetidos({ repetidos, comparacao }: { repetidos: Repeticao[]; comparacao: "nenhuma" | "falhou" | { feitos: number; total: number } }) {
  return (
    <div className="mt-3 flex flex-col gap-2 text-sm empty:hidden">
      {repetidos.length > 0 && (
        <Aviso tom="alerta">
          <strong>{repetidos.some((r) => r.inteiro) ? "Bilhete repetido" : "Jogo repetido"}</strong>
          <ul className="mt-1 flex flex-col gap-2">
            {repetidos.map((r) => (
              <li key={`${r.nome}-${r.original}`} className="wrap-anywhere">
                {r.nome} {r.inteiro ? "tem os mesmos números do" : "tem números que já estão no"} {r.original}:
                {r.chaves.map((c) => (
                  <span key={c} className="tabular block">
                    {c.replaceAll("-", " ")}
                  </span>
                ))}
              </li>
            ))}
          </ul>
          <p className="mt-2">Se for o mesmo comprovante, exclua a cópia em “Ver arquivos”. Se não for, a aposta pode ter sido feita duas vezes.</p>
        </Aviso>
      )}
      {comparacao === "falhou" && <p className="text-xs text-suave">Não deu para comparar com todos os bilhetes anteriores.</p>}
      {typeof comparacao === "object" && (
        <p className="text-xs text-suave">
          Procurando repetidos nos bilhetes anteriores ({comparacao.feitos + 1} de {comparacao.total})…
        </p>
      )}
    </div>
  );
}

function comOuSem(atuais: ReadonlySet<string>, jogoId: string): ReadonlySet<string> {
  const novos = new Set(atuais);
  if (!novos.delete(jogoId)) novos.add(jogoId);
  return novos;
}

function resumir(jogos: Jogo[], leituras: (LeituraDoBilhete | null)[], concurso: number): { resumo: Resumo; marcar: string[] } {
  const lidas = leituras.filter((l) => l !== null);
  const encontrados = [...new Map(lidas.flatMap((l) => l.encontrados).map((j) => [j.id, j])).values()].sort((a, b) => a.numero - b.numero);
  const ids = new Set(encontrados.map((j) => j.id));
  const semPar = lidas.flatMap((l) => l.semPar).filter((s) => !s.parecido || !ids.has(s.parecido.id));
  const parecidos = new Map(semPar.flatMap((s) => (s.parecido ? [[s.parecido.id, { jogo: s.parecido, lido: s.dezenas }] as const] : [])));
  // Bilhete de outro concurso pode ter os mesmos números: aparece, mas não vem marcado.
  const doConcurso = new Set(lidas.filter((l) => valeNoConcurso(l.concursos, concurso)).flatMap((l) => l.encontrados.map((j) => j.id)));
  const semParecido = semPar.filter((s) => !s.parecido).map((s) => s.dezenas);
  const outros = lidas.flatMap((l) => (l.concursos && !valeNoConcurso(l.concursos, concurso) ? [l.concursos.de] : []));
  return {
    resumo: {
      jogos,
      encontrados,
      parecidos: [...parecidos.values()],
      foraDoBolao: semParecido.filter((d) => !d.includes(null)) as number[][],
      incompletos: semParecido.filter((d) => d.includes(null)),
      semLeitura: leituras.flatMap((l, i) => (!l || l.encontrados.length + l.semPar.length === 0 ? [i + 1] : [])),
      outrosConcursos: [...new Set(outros)],
    },
    marcar: encontrados.filter((j) => !j.apostadoEm && doConcurso.has(j.id)).map((j) => j.id),
  };
}

function ResumoDaLeitura({
  resumo,
  todos,
  bolao,
  escolhidos,
  alternar,
  travado,
  children,
}: {
  resumo: Resumo;
  todos: boolean;
  bolao: Bolao;
  escolhidos: ReadonlySet<string>;
  alternar: (jogoId: string) => void;
  travado: boolean;
  /** Os marcados que não apareceram em nenhum bilhete; só faz sentido quando todos foram lidos. */
  children: (semBilhete: Jogo[]) => ReactNode;
}) {
  const { jogos, encontrados, parecidos, foraDoBolao, incompletos, semLeitura, outrosConcursos } = resumo;
  const paraMarcar = encontrados.filter((j) => !j.apostadoEm);
  const jaMarcados = encontrados.length - paraMarcar.length;
  const naLeitura = new Set([...encontrados, ...parecidos.map((p) => p.jogo)].map((j) => j.id));
  const semBilhete = jogos.filter((j) => j.apostadoEm && !naLeitura.has(j.id));
  const faltam = jogos.filter((j) => !j.apostadoEm && !naLeitura.has(j.id));

  return (
    <div className="mt-3 flex flex-col gap-4 text-sm">
      {semLeitura.length > 0 && (
        <Aviso tom="alerta">
          {todos ? `Não deu para ler nenhum jogo em: ${semLeitura.map((n) => `bilhete ${n}`).join(", ")}.` : "Não deu para ler os jogos de um dos arquivos."} Tente uma foto mais de
          perto, reta e sem sombra, ou marque à mão na aba Jogos.
        </Aviso>
      )}
      {outrosConcursos.length > 0 && (
        <Aviso tom="alerta">
          Há bilhete do concurso {outrosConcursos.join(", ")}, e este bolão é do {bolao.concurso}. Os jogos dele não vieram selecionados: confira antes de marcar.
        </Aviso>
      )}

      {paraMarcar.length > 0 && (
        <Grupo titulo={`Estão no bilhete (${paraMarcar.length})`}>
          {paraMarcar.map((j) => (
            <Opcao key={j.id} jogo={j} marcado={escolhidos.has(j.id)} travado={travado} aoAlternar={() => alternar(j.id)} />
          ))}
        </Grupo>
      )}
      {jaMarcados > 0 && (
        <p>
          <strong className="text-marca-700 dark:text-marca-300">✓</strong> {jaMarcados === 1 ? "1 jogo do bilhete já estava marcado" : `${jaMarcados} jogos do bilhete já estavam marcados`} como
          apostado{jaMarcados === 1 ? "" : "s"}.
        </p>
      )}
      {parecidos.length > 0 && (
        <Grupo titulo={`Quase iguais, confira (${parecidos.length})`} ajuda="A leitura pode ter errado, ou o número foi apostado ou cadastrado errado. Compare com o bilhete.">
          {parecidos.map(({ jogo, lido }) => (
            <Opcao key={jogo.id} jogo={jogo} soLeitura={jogo.apostadoEm !== null} lido={lido} marcado={escolhidos.has(jogo.id)} travado={travado} aoAlternar={() => alternar(jogo.id)} />
          ))}
        </Grupo>
      )}
      {foraDoBolao.length > 0 && (
        <Grupo titulo={`No bilhete, mas não no bolão (${foraDoBolao.length})`}>
          {foraDoBolao.map((d, i) => (
            <li key={i} className="tabular py-1.5">
              {escrever(d)}
            </li>
          ))}
        </Grupo>
      )}
      {incompletos.length > 0 && (
        <Grupo titulo={`Não deu para ler inteiro (${incompletos.length})`} ajuda="Compare com o bilhete e marque à mão na aba Jogos.">
          {incompletos.map((d, i) => (
            <li key={i} className="tabular py-1.5">
              {escrever(d)}
            </li>
          ))}
        </Grupo>
      )}
      {todos && children(semBilhete)}
      {faltam.length > 0 ? (
        <>
          <Grupo titulo={`Ainda falta apostar (${faltam.length})`} ajuda={todos ? "Não estão marcados nem apareceram nos bilhetes." : "Não estão marcados nem apareceram no que você acabou de enviar."}>
            {faltam.map((j) => (
              <LinhaSimples key={j.id} jogo={j} />
            ))}
          </Grupo>
          <CompartilharJogos bolao={bolao} situacao="faltantes" jogos={faltam} />
        </>
      ) : (
        paraMarcar.length + parecidos.length === 0 && jogos.length > 0 && semBilhete.length === 0 && <Aviso tom="sucesso">Todos os jogos do bolão estão apostados.</Aviso>
      )}
    </div>
  );
}

function Grupo({ titulo, ajuda, children }: { titulo: string; ajuda?: string; children: ReactNode }) {
  return (
    <section>
      <h3 className="font-bold">{titulo}</h3>
      {ajuda && <p className="text-xs text-suave">{ajuda}</p>}
      <ul className="mt-1 divide-y divide-borda">{children}</ul>
    </section>
  );
}

function Opcao({ jogo, soLeitura = false, lido, marcado, travado, aoAlternar }: { jogo: Jogo; soLeitura?: boolean; lido?: (number | null)[]; marcado: boolean; travado: boolean; aoAlternar: () => void }) {
  const texto = (
    <span className="min-w-0">
      <span className="block">
        <strong>Jogo {jogo.numero}</strong> <span className="text-suave">· {jogo.autorNome}</span>
      </span>
      <span className="tabular block">
        {lido && "No bolão: "}
        {escrever(jogo.dezenas)}
      </span>
      {lido && <span className="tabular block">No bilhete: {escrever(lido)}</span>}
    </span>
  );
  return (
    <li>
      {soLeitura ? (
        <div className="py-2">
          {texto}
          <span className="text-xs text-suave">Já marcado como apostado.</span>
        </div>
      ) : (
        <label className="flex min-h-11 cursor-pointer items-center gap-3 py-2">
          <input type="checkbox" className="size-5 shrink-0 accent-marca-600" checked={marcado} disabled={travado} onChange={aoAlternar} />
          {texto}
        </label>
      )}
    </li>
  );
}

function LinhaSimples({ jogo }: { jogo: Jogo }) {
  return (
    <li className="py-1.5">
      <strong>Jogo {jogo.numero}</strong> <span className="text-suave">· {jogo.autorNome}</span>
      <span className="tabular block">{escrever(jogo.dezenas)}</span>
    </li>
  );
}
