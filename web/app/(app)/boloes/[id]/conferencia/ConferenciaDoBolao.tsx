"use client";

import { useParams } from "next/navigation";
import { useState } from "react";
import { api, useApi, useApiOuNada } from "@/lib/api";
import { erroQueImpede } from "@/lib/erros";
import { formatarData, formatarDataHora, plural } from "@/lib/formatos";
import { contarJogosPorPessoa } from "@/lib/jogosPorPessoa";
import { podeOrganizar, type Bolao, type Conferencia, type FonteDoResultado, type JogoConferido } from "@/lib/tipos";
import { useContagem } from "@/lib/useContagem";
import { useEnvio } from "@/lib/useEnvio";
import { useResultadoOficial, type EstadoDaBusca } from "@/lib/useResultadoOficial";
import { useApiUsuario } from "@/lib/useUsuario";
import { Confirmacao } from "@/components/Confirmacao";
import { Dezenas } from "@/components/dezenas";
import { Chuva } from "@/components/efeitos";
import { ErroAoCarregar, SemAtualizar } from "@/components/Erro";
import { FiltroPorPessoa } from "@/components/FiltroPorPessoa";
import { SeletorDeDezenas } from "@/components/SeletorDeDezenas";
import { Aviso, Botao, Carregando, Cartao, Etiqueta, TituloDoCartao, Vazio } from "@/components/ui";

export function ConferenciaDoBolao() {
  const { id } = useParams<{ id: string }>();
  const bolao = useApi<Bolao>(`pools/${id}`);
  const conferencia = useApiOuNada<Conferencia>(`pools/${id}/check`, "resultado_indisponivel");
  const eu = useApiUsuario();
  const [corrigindo, setCorrigindo] = useState(false);
  const limpeza = useEnvio();
  const [pessoa, setPessoa] = useState<string | null>(null);

  const { estado: busca, buscar } = useResultadoOficial(
    id,
    bolao.data?.concurso,
    conferencia.data !== undefined && conferencia.data?.resultado.fonte !== "Api",
    () => conferencia.mutate(),
  );

  const recarregar = () => void (bolao.mutate(), conferencia.mutate());
  const erro = erroQueImpede(bolao.error, bolao.data) ?? erroQueImpede(conferencia.error, conferencia.data);
  if (erro) return <ErroAoCarregar erro={erro} tentarDeNovo={recarregar} />;
  if (!bolao.data || conferencia.data === undefined) return <Carregando />;

  // A Api só aceita o digitado depois do prazo dos jogos.
  const podeInformar = podeOrganizar(bolao.data.meuPapel) && !bolao.data.aceitaJogos;
  async function limpar() {
    const ok = await limpeza.enviar(async () => {
      await api(`pools/${id}/result`, "DELETE");
      return true;
    });
    if (ok) await conferencia.mutate(undefined, { revalidate: true });
    return !!ok;
  }
  const aoInformar = () => {
    setCorrigindo(false);
    return conferencia.mutate();
  };

  const semAtualizar = <SemAtualizar erro={bolao.error ?? conferencia.error} tentarDeNovo={recarregar} />;
  if (!conferencia.data)
    return (
      <div className="flex flex-col gap-4">
        {semAtualizar}
        <Vazio titulo="O resultado ainda não saiu.">
          {podeInformar
            ? "Depois do sorteio o app busca sozinho. Se demorar, informe as dezenas abaixo."
            : "Depois do sorteio o app busca sozinho, e a conferência aparece aqui."}
        </Vazio>
        <BuscaDoResultadoDoConcurso concurso={bolao.data.concurso} estado={busca} buscar={buscar} />
        {podeInformar && <InformarResultado bolaoId={id} aoInformar={aoInformar} />}
      </div>
    );

  const { resultado, jogos, totais, possoCorrigir, possoLimpar, sorteadoAntesDoPrazo } = conferencia.data;
  const podeCorrigir = possoCorrigir && podeInformar;
  const premiados = jogos.filter((j) => j.senas + j.quinas + j.quadras > 0);
  const visiveis = pessoa ? jogos.filter((j) => j.autorId === pessoa) : jogos;

  return (
    <div className="flex flex-col gap-4">
      {semAtualizar}
      {premiados.length > 0 && <Chuva key={resultado.dezenas.join()} />}
      <Cartao>
        <TituloDoCartao
          acao={
            podeCorrigir && !corrigindo ? (
              <span className="flex gap-1">
                <Botao variante="fantasma" className="min-h-11 px-2 text-xs" onClick={() => setCorrigindo(true)}>
                  Corrigir
                </Botao>
                {possoLimpar && (
                  <Confirmacao
                    rotulo="Limpar"
                    rotuloAcessivel="Limpar resultado"
                    className="px-2 text-xs text-red-700 dark:text-red-300"
                    titulo="Limpar o resultado informado?"
                    acao="Limpar"
                    perigo
                    carregando={limpeza.carregando}
                    erro={limpeza.erro}
                    aoAbrir={limpeza.limparErro}
                    aoConfirmar={limpar}
                  >
                    A conferência some até o app achar o resultado ou alguém informar de novo. Os jogos continuam.
                  </Confirmacao>
                )}
              </span>
            ) : undefined
          }
        >
          Resultado do concurso {resultado.concurso}
        </TituloDoCartao>
        <Dezenas dezenas={resultado.dezenas} estilo="ouro" animacao="sorteio" />
        <p className="mt-2 text-xs text-suave">
          {ORIGENS[resultado.fonte]}
          {resultado.dataDoSorteio && ` · sorteio em ${formatarData(resultado.dataDoSorteio)}`} · registrado em {formatarDataHora(resultado.registradoEm)}
        </p>
      </Cartao>

      {resultado.fonte === "Reserva" && (
        <Aviso tom="alerta">
          A Caixa não respondeu ao app, então este resultado veio da Loterias API, que não é oficial.{" "}
          <a href="https://loterias.caixa.gov.br/Paginas/Mega-Sena.aspx" target="_blank" rel="noreferrer" className="font-semibold underline">
            Confira no site da Caixa
          </a>{" "}
          antes de dividir o prêmio.{podeCorrigir && " Se estiver errado, use Corrigir."}
        </Aviso>
      )}
      {sorteadoAntesDoPrazo && (
        <Aviso tom="alerta">
          Este sorteio foi antes do fim do prazo dos jogos. Confira se {resultado.concurso} é mesmo o concurso do bolão; o organizador pode corrigir em Resumo, Editar.
        </Aviso>
      )}
      {resultado.fonte === "Manual" && !corrigindo && <BuscaDoResultadoDoConcurso concurso={resultado.concurso} estado={busca} buscar={buscar} />}

      {corrigindo && podeCorrigir && <InformarResultado bolaoId={id} inicial={resultado.dezenas} aoInformar={aoInformar} aoCancelar={() => setCorrigindo(false)} />}

      <div className="grid grid-cols-3 gap-2">
        <Total nome="Senas" valor={totais.senas} indice={7} />
        <Total nome="Quinas" valor={totais.quinas} indice={8} />
        <Total nome="Quadras" valor={totais.quadras} indice={9} />
      </div>

      {premiados.length > 0 ? (
        <Aviso tom="sucesso">
          {plural(premiados.length, "jogo premiado", "jogos premiados")}! O organizador informa o valor recebido na aba Rateio.
        </Aviso>
      ) : (
        jogos.length > 0 && <Aviso tom="info">Nenhum jogo premiado desta vez.</Aviso>
      )}

      <Cartao>
        <TituloDoCartao>Jogos conferidos ({visiveis.length})</TituloDoCartao>
        <FiltroPorPessoa
          pessoas={contarJogosPorPessoa(bolao.data.participantes, jogos, eu?.id)}
          total={jogos.length}
          selecionada={pessoa}
          aoSelecionar={setPessoa}
          euId={eu?.id}
        />
        {visiveis.length === 0 ? (
          <Vazio titulo={pessoa ? "Essa pessoa não fez jogos." : "Nenhum jogo para conferir."} />
        ) : (
          <ul key={pessoa} className="divide-y divide-borda">
            {visiveis.map((j, i) => (
              <LinhaConferida key={j.jogoId} jogo={j} indice={i} />
            ))}
          </ul>
        )}
      </Cartao>
    </div>
  );
}

const ORIGENS: Record<FonteDoResultado, string> = {
  Api: "Resultado oficial da Caixa",
  Reserva: "Resultado obtido pela Loterias API",
  Manual: "Informado pelo organizador",
};

const MENSAGENS_DA_BUSCA: Record<EstadoDaBusca, string> = {
  buscando: "Procurando o resultado…",
  Encontrado: "Resultado encontrado.",
  NaoSorteado: "O resultado ainda não foi publicado.",
  Falhou: "Não foi possível buscar o resultado agora.",
  CorrecaoMantida: "A busca trouxe outras dezenas. Vale a correção feita por um organizador; confira no site da Caixa.",
  SorteadoAntesDoPrazo: "Este concurso já tinha sido sorteado antes do fim do prazo dos jogos. O organizador pode corrigir o número em Resumo, Editar.",
};

function BuscaDoResultadoDoConcurso({ concurso, estado, buscar }: { concurso: number; estado: EstadoDaBusca; buscar: () => void }) {
  return (
    <div className="flex items-center justify-between gap-3 rounded-2xl border border-borda bg-superficie px-4 py-2 text-sm">
      <p role="status" className="text-suave">
        <strong className="text-texto">Concurso {concurso}.</strong> {MENSAGENS_DA_BUSCA[estado]}
      </p>
      <Botao variante="fantasma" className="shrink-0 px-2 text-xs" carregando={estado === "buscando"} onClick={buscar}>
        Buscar de novo
      </Botao>
    </div>
  );
}

function Total({ nome, valor, indice }: { nome: string; valor: number; indice: number }) {
  const animado = Math.round(useContagem(valor, 900));
  return (
    <div
      style={{ "--i": indice } as React.CSSProperties}
      className={`surgir rounded-2xl border p-3 text-center transition-transform hover:-translate-y-1 ${
        valor > 0 ? "pulso-ouro border-ouro-400 bg-ouro-100 text-amber-950 dark:bg-ouro-600/15 dark:text-ouro-100" : "border-borda bg-superficie"
      }`}
    >
      <p className="tabular font-display text-3xl font-extrabold">{animado}</p>
      <p className="text-xs font-semibold tracking-wide uppercase opacity-70">{nome}</p>
    </div>
  );
}

function LinhaConferida({ jogo, indice }: { jogo: JogoConferido; indice: number }) {
  const faixas = [
    jogo.senas && plural(jogo.senas, "sena", "senas"),
    jogo.quinas && plural(jogo.quinas, "quina", "quinas"),
    jogo.quadras && plural(jogo.quadras, "quadra", "quadras"),
  ].filter(Boolean);
  return (
    <li
      style={{ "--i": Math.min(indice, 10) } as React.CSSProperties}
      className={`surgir -mx-2 flex flex-col gap-2 rounded-xl px-2 py-3 ${faixas.length ? "bg-ouro-100/60 dark:bg-ouro-600/10" : ""}`}
    >
      <div className="flex items-center justify-between gap-2 text-sm">
        <span>
          <strong>Jogo {jogo.numero}</strong> <span className="text-suave">· {jogo.autorNome}</span>
        </span>
        <Etiqueta tom={faixas.length ? "verde" : "neutro"}>{plural(jogo.acertos, "acerto", "acertos")}</Etiqueta>
      </div>
      <Dezenas dezenas={jogo.dezenas} acertadas={jogo.dezenasAcertadas} />
      {faixas.length > 0 && <p className="text-sm font-semibold text-marca-700 dark:text-marca-200">{faixas.join(" · ")}</p>}
    </li>
  );
}

function InformarResultado({
  bolaoId,
  inicial = [],
  aoInformar,
  aoCancelar,
}: {
  bolaoId: string;
  inicial?: number[];
  aoInformar: () => Promise<unknown>;
  aoCancelar?: () => void;
}) {
  const [dezenas, setDezenas] = useState(inicial);
  const [data, setData] = useState("");
  const { carregando, erro, enviar } = useEnvio();

  async function informar() {
    const ok = await enviar(() => api(`pools/${bolaoId}/result`, "PUT", { dezenas, dataDoSorteio: data || null }));
    if (ok) await aoInformar();
  }

  return (
    <Cartao>
      <TituloDoCartao
        acao={
          aoCancelar && (
            <Botao variante="fantasma" className="px-2 text-sm" onClick={aoCancelar}>
              Cancelar
            </Botao>
          )
        }
      >
        Informar resultado
      </TituloDoCartao>
      <p className="mb-3 text-sm text-suave">Confira com o resultado oficial. Vale só para este bolão, até o app achar o da Caixa.</p>
      <SeletorDeDezenas
        quantidade={6}
        valor={dezenas}
        aoMudar={setDezenas}
        surpresinha={false}
        aviso={erro && <Aviso tom="erro">{erro.message}</Aviso>}
        acao={
          <Botao className="flex-1" disabled={dezenas.length !== 6} carregando={carregando} onClick={informar}>
            Salvar resultado
          </Botao>
        }
      >
        <div>
          <label htmlFor="dataDoSorteio" className="mb-1.5 block text-sm font-medium">
            Data do sorteio (opcional)
          </label>
          <input
            id="dataDoSorteio"
            type="date"
            value={data}
            onChange={(e) => setData(e.target.value)}
            className="min-h-11 w-full rounded-xl border border-contorno bg-superficie px-3 text-base"
          />
        </div>
      </SeletorDeDezenas>
    </Cartao>
  );
}
