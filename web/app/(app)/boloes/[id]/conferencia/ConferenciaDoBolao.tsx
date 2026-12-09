"use client";

import { useParams } from "next/navigation";
import { useState } from "react";
import { api, useApi } from "@/lib/api";
import { formatarData, formatarDataHora, plural } from "@/lib/formatos";
import { contarJogosPorPessoa } from "@/lib/jogosPorPessoa";
import { podeOrganizar, type Bolao, type Conferencia, type JogoConferido } from "@/lib/tipos";
import { useContagem } from "@/lib/useContagem";
import { useEnvio } from "@/lib/useEnvio";
import { useApiUsuario } from "@/lib/useUsuario";
import { Dezenas } from "@/components/dezenas";
import { Chuva } from "@/components/efeitos";
import { ErroAoCarregar } from "@/components/Erro";
import { FiltroPorPessoa } from "@/components/FiltroPorPessoa";
import { SeletorDeDezenas } from "@/components/SeletorDeDezenas";
import { Aviso, Botao, Carregando, Cartao, Etiqueta, TituloDoCartao, Vazio } from "@/components/ui";

export function ConferenciaDoBolao() {
  const { id } = useParams<{ id: string }>();
  const bolao = useApi<Bolao>(`pools/${id}`);
  const conferencia = useApi<Conferencia>(`pools/${id}/check`, { shouldRetryOnError: false });
  const eu = useApiUsuario();
  const [corrigindo, setCorrigindo] = useState(false);
  const [pessoa, setPessoa] = useState<string | null>(null);

  const semResultado = conferencia.error?.codigo === "resultado_indisponivel";
  const erro = bolao.error ?? (semResultado ? undefined : conferencia.error);
  if (erro) return <ErroAoCarregar erro={erro} tentarDeNovo={() => (bolao.mutate(), conferencia.mutate())} />;
  if (!bolao.data || (!conferencia.data && !semResultado)) return <Carregando />;

  const organiza = podeOrganizar(bolao.data.meuPapel);
  const aoInformar = () => {
    setCorrigindo(false);
    return conferencia.mutate();
  };

  if (semResultado || !conferencia.data)
    return (
      <div className="flex flex-col gap-4">
        <Vazio titulo="O resultado ainda não saiu.">
          {organiza ? "Assim que o sorteio acontecer, informe as dezenas sorteadas abaixo." : "Quando o organizador informar as dezenas sorteadas, a conferência aparece aqui."}
        </Vazio>
        {organiza && <InformarResultado bolaoId={id} aoInformar={aoInformar} />}
      </div>
    );

  const { resultado, jogos, totais } = conferencia.data;
  const premiados = jogos.filter((j) => j.senas + j.quinas + j.quadras > 0);
  const visiveis = pessoa ? jogos.filter((j) => j.autorId === pessoa) : jogos;

  return (
    <div className="flex flex-col gap-4">
      {premiados.length > 0 && <Chuva key={resultado.dezenas.join()} />}
      <Cartao>
        <TituloDoCartao
          acao={
            organiza && resultado.fonte === "Manual" && !corrigindo ? (
              <Botao variante="fantasma" className="min-h-9 px-2 text-xs" onClick={() => setCorrigindo(true)}>
                Corrigir
              </Botao>
            ) : undefined
          }
        >
          Resultado do concurso {resultado.concurso}
        </TituloDoCartao>
        <Dezenas dezenas={resultado.dezenas} estilo="ouro" animacao="sorteio" />
        <p className="mt-2 text-xs text-suave">
          {resultado.fonte === "Api" ? "Resultado oficial da Caixa" : "Informado pelo organizador"}
          {resultado.dataDoSorteio && ` · sorteio em ${formatarData(resultado.dataDoSorteio)}`} · registrado em {formatarDataHora(resultado.registradoEm)}
        </p>
      </Cartao>

      {corrigindo && <InformarResultado bolaoId={id} inicial={resultado.dezenas} aoInformar={aoInformar} aoCancelar={() => setCorrigindo(false)} />}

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
      <TituloDoCartao>Informar resultado</TituloDoCartao>
      <p className="mb-3 text-sm text-suave">Confira com o resultado oficial. O resultado vale para todos os bolões deste concurso.</p>
      <SeletorDeDezenas quantidade={6} valor={dezenas} aoMudar={setDezenas} />
      <label htmlFor="dataDoSorteio" className="mt-3 mb-1.5 block text-sm font-medium">
        Data do sorteio (opcional)
      </label>
      <input
        id="dataDoSorteio"
        type="date"
        value={data}
        onChange={(e) => setData(e.target.value)}
        className="min-h-11 w-full rounded-xl border border-borda bg-superficie px-3 text-base"
      />
      {erro && <Aviso tom="erro" className="mt-3">{erro.message}</Aviso>}
      <div className="mt-3 flex gap-2">
        <Botao className="flex-1" disabled={dezenas.length !== 6} carregando={carregando} onClick={informar}>
          Salvar resultado
        </Botao>
        {aoCancelar && (
          <Botao variante="secundario" onClick={aoCancelar}>
            Cancelar
          </Botao>
        )}
      </div>
    </Cartao>
  );
}
