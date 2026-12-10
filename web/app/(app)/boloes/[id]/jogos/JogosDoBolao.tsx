"use client";

import { useParams } from "next/navigation";
import { useState } from "react";
import { api, useApi } from "@/lib/api";
import { erroQueImpede } from "@/lib/erros";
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
                    <LinhaDoJogo jogo={j} bolaoId={b.id} podeMexer={podeMexer} aoEditar={() => setEditando(j.id)} aoRemover={atualizar} />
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

function LinhaDoJogo({ jogo, bolaoId, podeMexer, aoEditar, aoRemover }: { jogo: Jogo; bolaoId: string; podeMexer: boolean; aoEditar: () => void; aoRemover: () => void }) {
  const { carregando, erro, enviar, limparErro } = useEnvio();

  async function remover() {
    const ok = await enviar(async () => {
      await api(`pools/${bolaoId}/games/${jogo.id}`, "DELETE");
      return true;
    });
    if (ok) aoRemover();
    return !!ok;
  }

  return (
    <div className="flex flex-col gap-2">
      <div className="flex items-center justify-between gap-2 text-sm">
        <span>
          <strong>Jogo {jogo.numero}</strong> <span className="text-suave">· {jogo.autorNome}</span>
        </span>
        {jogo.copiadoDeJogoId && <Etiqueta>Importado</Etiqueta>}
      </div>
      <Dezenas dezenas={jogo.dezenas} animacao="surgir" />
      {podeMexer && (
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
            aoConfirmar={remover}
          >
            As dezenas {jogo.dezenas.map(formatarDezena).join(" ")} saem do bolão. Não dá para desfazer.
          </Confirmacao>
        </div>
      )}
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
