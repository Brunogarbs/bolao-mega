"use client";

import { useParams } from "next/navigation";
import { useState } from "react";
import { api, useApi } from "@/lib/api";
import { erroQueImpede, type ErroDaApi } from "@/lib/erros";
import { formatarDataHora, formatarDezena, formatarMoeda, plural } from "@/lib/formatos";
import { contarJogosPorPessoa } from "@/lib/jogosPorPessoa";
import { podeOrganizar, type Bolao, type Jogo } from "@/lib/tipos";
import { useApiUsuario } from "@/lib/useUsuario";
import { useEnvio } from "@/lib/useEnvio";
import { Confirmacao } from "@/components/Confirmacao";
import { Dezenas } from "@/components/dezenas";
import { ErroAoCarregar, SemAtualizar } from "@/components/Erro";
import { FiltroPorPessoa } from "@/components/FiltroPorPessoa";
import { SeletorDeDezenas } from "@/components/SeletorDeDezenas";
import { Aviso, Botao, Carregando, Cartao, Etiqueta, TituloDoCartao, Vazio } from "@/components/ui";
import { ImportarJogos } from "./ImportarJogos";
import { ImportarPlanilha } from "./ImportarPlanilha";

export function JogosDoBolao() {
  const { id } = useParams<{ id: string }>();
  const bolao = useApi<Bolao>(`pools/${id}`);
  const jogos = useApi<Jogo[]>(`pools/${id}/games`);
  const eu = useApiUsuario();
  const [editando, setEditando] = useState<string | null>(null);
  const [pessoa, setPessoa] = useState<string | null>(null);

  const recarregar = () => void (bolao.mutate(), jogos.mutate());
  const erro = erroQueImpede(bolao.error, bolao.data) ?? erroQueImpede(jogos.error, jogos.data);
  if (erro) return <ErroAoCarregar erro={erro} tentarDeNovo={recarregar} />;
  if (!bolao.data || !jogos.data) return <Carregando />;

  const b = bolao.data;
  const organiza = podeOrganizar(b.meuPapel);
  const participa = b.minhaParticipacaoId !== null;
  const cheio = b.jogosCadastrados >= b.jogosQueCabem;
  const visiveis = pessoa ? jogos.data.filter((j) => j.autorId === pessoa) : jogos.data;
  const atualizar = () => Promise.all([bolao.mutate(), jogos.mutate()]);

  return (
    <div className="flex flex-col gap-4">
      <SemAtualizar erro={bolao.error ?? jogos.error} tentarDeNovo={recarregar} />
      {!b.aceitaJogos ? (
        <Aviso tom="info">O prazo para jogos acabou em {formatarDataHora(b.prazoParaJogos)}. Os jogos não podem mais ser alterados.</Aviso>
      ) : !participa ? (
        <>
          <Aviso tom="alerta">Entre no bolão (aba Resumo) para cadastrar jogos.</Aviso>
          {/* Quem só organiza ainda pode trazer a planilha com os jogos dos outros. */}
          {organiza && b.participantes.length > 0 && <ImportarPlanilha bolao={b} aoImportar={atualizar} />}
        </>
      ) : (
        <>
          {cheio && (
            <Aviso tom="alerta">
              {b.jogosQueCabem === 0
                ? `O arrecadado (${formatarMoeda(b.arrecadado)}) ainda não paga um jogo de ${formatarMoeda(b.precoPorJogo)}.`
                : `O arrecadado só paga ${plural(b.jogosQueCabem, "jogo", "jogos")} e o bolão já tem ${b.jogosCadastrados}.`}{" "}
              Novos jogos dependem de mais pagamentos.
            </Aviso>
          )}
          <NovoJogo bolao={b} aoCadastrar={atualizar} />
          <ImportarPlanilha bolao={b} aoImportar={atualizar} />
          <ImportarJogos bolao={b} aoImportar={atualizar} />
        </>
      )}

      <Cartao>
        <TituloDoCartao>Jogos do bolão ({visiveis.length})</TituloDoCartao>
        <Apostados bolaoId={b.id} jogos={visiveis} organiza={organiza} daPessoa={pessoa !== null} aoMudar={atualizar} />
        <FiltroPorPessoa
          pessoas={contarJogosPorPessoa(b.participantes, jogos.data, eu?.id)}
          total={jogos.data.length}
          selecionada={pessoa}
          aoSelecionar={setPessoa}
          euId={eu?.id}
        />
        {visiveis.length === 0 ? (
          <Vazio titulo={pessoa ? "Essa pessoa ainda não fez jogos." : "Nenhum jogo ainda."} />
        ) : (
          <ul key={pessoa} className="divide-y divide-borda">
            {visiveis.map((j) => {
              const podeMexer = b.aceitaJogos && (organiza || j.autorId === eu?.id);
              return (
                <li key={j.id} className="py-3">
                  {editando === j.id ? (
                    <EditarJogo bolao={b} jogo={j} aoTerminar={() => (setEditando(null), atualizar())} aoCancelar={() => setEditando(null)} />
                  ) : (
                    <LinhaDoJogo jogo={j} bolaoId={b.id} podeMexer={podeMexer} organiza={organiza} aoEditar={() => setEditando(j.id)} aoMudar={atualizar} />
                  )}
                </li>
              );
            })}
          </ul>
        )}
      </Cartao>
    </div>
  );
}

/** Marcar na lotérica: quantos já foram e, para quem organiza, marcar de uma vez os que faltam (da lista à vista). */
function Apostados({ bolaoId, jogos, organiza, daPessoa, aoMudar }: { bolaoId: string; jogos: Jogo[]; organiza: boolean; daPessoa: boolean; aoMudar: () => Promise<unknown> }) {
  const { carregando, erro, enviar, limparErro } = useEnvio();
  if (jogos.length === 0) return null;
  const faltam = jogos.filter((j) => !j.apostadoEm);

  async function marcarTodos() {
    const ok = await enviar(async () => {
      await api(`pools/${bolaoId}/games/played`, "PUT", { jogoIds: faltam.map((j) => j.id), apostado: true });
      return true;
    });
    if (ok) await aoMudar();
    return !!ok;
  }

  return (
    <div className="mb-3 flex flex-wrap items-center justify-between gap-x-3 gap-y-1 rounded-xl bg-superficie-2 px-3 py-2 text-sm">
      <span>
        {faltam.length === 0 ? (
          <strong className="text-marca-700 dark:text-marca-300">✓ Todos apostados na lotérica</strong>
        ) : (
          <>
            <strong>{jogos.length - faltam.length}</strong> de {jogos.length} apostados na lotérica
          </>
        )}
      </span>
      {organiza && faltam.length > 0 && (
        <Confirmacao
          rotulo={daPessoa ? "Marcar os desta pessoa" : "Marcar todos"}
          className="px-2 text-sm"
          titulo={`Marcar ${plural(faltam.length, "jogo", "jogos")} como apostado${faltam.length === 1 ? "" : "s"}?`}
          acao="Marcar"
          carregando={carregando}
          erro={erro}
          aoAbrir={limparErro}
          aoConfirmar={marcarTodos}
        >
          Faça isso depois de registrar os jogos na lotérica. Apostados, eles não podem ser alterados nem removidos até alguém desmarcar.
        </Confirmacao>
      )}
    </div>
  );
}

function LinhaDoJogo({
  jogo,
  bolaoId,
  podeMexer,
  organiza,
  aoEditar,
  aoMudar,
}: {
  jogo: Jogo;
  bolaoId: string;
  podeMexer: boolean;
  organiza: boolean;
  aoEditar: () => void;
  aoMudar: () => Promise<unknown>;
}) {
  const { carregando, erro, enviar, limparErro } = useEnvio();
  const marcacao = useEnvio();
  const apostado = jogo.apostadoEm !== null;

  async function remover() {
    const ok = await enviar(async () => {
      await api(`pools/${bolaoId}/games/${jogo.id}`, "DELETE");
      return true;
    });
    if (ok) await aoMudar();
    return !!ok;
  }

  async function alternarApostado() {
    const ok = await marcacao.enviar(async () => {
      await api(`pools/${bolaoId}/games/played`, "PUT", { jogoIds: [jogo.id], apostado: !apostado });
      return true;
    });
    if (ok) await aoMudar();
  }

  return (
    <div className="flex flex-col gap-2">
      <div className="flex items-center justify-between gap-2 text-sm">
        <span>
          <strong>Jogo {jogo.numero}</strong> <span className="text-suave">· {jogo.autorNome}</span>
        </span>
        <span className="flex shrink-0 gap-1.5">
          {jogo.copiadoDeJogoId && <Etiqueta>Importado</Etiqueta>}
          <Etiqueta tom={apostado ? "verde" : "neutro"}>{apostado ? "Apostado ✓" : "Falta apostar"}</Etiqueta>
        </span>
      </div>
      <Dezenas dezenas={jogo.dezenas} animacao="surgir" />
      {marcacao.erro && <Aviso tom="erro">{marcacao.erro.message}</Aviso>}
      {(organiza || podeMexer) && (
        <div className="flex flex-wrap gap-2">
          {organiza && (
            <label className="flex min-h-11 cursor-pointer items-center gap-2 rounded-xl px-2 text-xs font-semibold">
              <input
                type="checkbox"
                className="size-5 accent-marca-600"
                checked={apostado}
                disabled={marcacao.carregando}
                onChange={alternarApostado}
                aria-label={`Jogo ${jogo.numero} apostado na lotérica`}
              />
              Apostado na lotérica
            </label>
          )}
          {podeMexer && apostado && !organiza && <p className="flex min-h-11 items-center text-xs text-suave">Já apostado: para mudar, peça a quem organiza para desmarcar.</p>}
          {podeMexer && !apostado && <AcoesDoJogo jogo={jogo} carregando={carregando} erro={erro} limparErro={limparErro} aoEditar={aoEditar} aoRemover={remover} />}
        </div>
      )}
    </div>
  );
}

function AcoesDoJogo({
  jogo,
  carregando,
  erro,
  limparErro,
  aoEditar,
  aoRemover,
}: {
  jogo: Jogo;
  carregando: boolean;
  erro: ErroDaApi | null;
  limparErro: () => void;
  aoEditar: () => void;
  aoRemover: () => Promise<boolean>;
}) {
  return (
    <div className="flex gap-2">
      <Botao variante="fantasma" className="px-2 text-xs" onClick={aoEditar}>
        Alterar
      </Botao>
      <Confirmacao
        rotulo="Remover"
        rotuloAcessivel={`Remover jogo ${jogo.numero}`}
        className="px-2 text-xs text-red-700 dark:text-red-300"
        titulo={`Remover o jogo ${jogo.numero}?`}
        acao="Remover"
        perigo
        carregando={carregando}
        erro={erro}
        aoAbrir={limparErro}
        aoConfirmar={aoRemover}
      >
        As dezenas {jogo.dezenas.map(formatarDezena).join(" ")} saem do bolão. Não dá para desfazer.
      </Confirmacao>
    </div>
  );
}

function NovoJogo({ bolao, aoCadastrar }: { bolao: Bolao; aoCadastrar: () => Promise<unknown> }) {
  const [dezenas, setDezenas] = useState<number[]>([]);
  const [salvo, setSalvo] = useState(false);
  const { carregando, erro, enviar, limparErro } = useEnvio();

  async function cadastrar() {
    const jogo = await enviar(() => api<Jogo>(`pools/${bolao.id}/games`, "POST", { dezenas }));
    if (jogo) {
      setDezenas([]);
      setSalvo(true);
      await aoCadastrar();
    }
  }

  return (
    <Cartao>
      <TituloDoCartao>Novo jogo</TituloDoCartao>
      <SeletorDeDezenas
        quantidade={bolao.dezenasPorJogo}
        valor={dezenas}
        aoMudar={(d) => {
          setDezenas(d);
          setSalvo(false);
          limparErro();
        }}
        aviso={erro ? <Aviso tom="erro">{erro.message}</Aviso> : salvo && <Aviso tom="sucesso">Jogo cadastrado!</Aviso>}
        acao={
          <Botao className="flex-1 px-3" disabled={dezenas.length !== bolao.dezenasPorJogo} carregando={carregando} onClick={cadastrar}>
            Cadastrar jogo
          </Botao>
        }
      />
    </Cartao>
  );
}

function EditarJogo({ bolao, jogo, aoTerminar, aoCancelar }: { bolao: Bolao; jogo: Jogo; aoTerminar: () => void; aoCancelar: () => void }) {
  const [dezenas, setDezenas] = useState(jogo.dezenas);
  const { carregando, erro, enviar } = useEnvio();

  async function salvar() {
    const ok = await enviar(() => api(`pools/${bolao.id}/games/${jogo.id}`, "PUT", { dezenas }));
    if (ok) aoTerminar();
  }

  return (
    <div className="flex flex-col gap-3">
      <div className="flex items-center justify-between gap-3">
        <p className="text-sm font-semibold">Alterando o jogo {jogo.numero}</p>
        <Botao variante="fantasma" className="px-2 text-sm" onClick={aoCancelar}>
          Cancelar
        </Botao>
      </div>
      <SeletorDeDezenas
        quantidade={bolao.dezenasPorJogo}
        valor={dezenas}
        aoMudar={setDezenas}
        aviso={erro && <Aviso tom="erro">{erro.message}</Aviso>}
        acao={
          <Botao className="flex-1 px-3" disabled={dezenas.length !== bolao.dezenasPorJogo} carregando={carregando} onClick={salvar}>
            Salvar jogo
          </Botao>
        }
      />
    </div>
  );
}
