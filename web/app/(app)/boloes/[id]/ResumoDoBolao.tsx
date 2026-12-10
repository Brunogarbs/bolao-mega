"use client";

import { useParams } from "next/navigation";
import { api, useApi } from "@/lib/api";
import { erroQueImpede } from "@/lib/erros";
import { formatarCodigo, formatarDataHora, formatarMoeda, NOMES_DAS_LOTERIAS, plural } from "@/lib/formatos";
import { podeOrganizar, type Bolao } from "@/lib/tipos";
import { useContagem } from "@/lib/useContagem";
import { useApiUsuario } from "@/lib/useUsuario";
import { useEnvio } from "@/lib/useEnvio";
import { ContagemRegressiva } from "@/components/efeitos";
import { ErroAoCarregar, SemAtualizar } from "@/components/Erro";
import { PedidosParaAprovar } from "@/components/PedidosParaAprovar";
import { Aviso, Botao, Carregando, Cartao, Linha, LinkBotao, TituloDoCartao } from "@/components/ui";
import { Bilhetes } from "./Bilhetes";
import { Convidar } from "./Convidar";
import { ExcluirBolao } from "./ExcluirBolao";
import { Pessoas } from "./Pessoas";
import { PixDoBolao } from "./PixDoBolao";
import { SaidaDoBolao } from "./SaidaDoBolao";

export function ResumoDoBolao() {
  const { id } = useParams<{ id: string }>();
  const { data: bolao, error, mutate } = useApi<Bolao>(`pools/${id}`);
  const eu = useApiUsuario();
  const participar = useEnvio();

  const erro = erroQueImpede(error, bolao);
  if (erro) return <ErroAoCarregar erro={erro} tentarDeNovo={() => mutate()} />;
  if (!bolao) return <Carregando />;

  const organiza = podeOrganizar(bolao.meuPapel);
  const minha = bolao.participantes.find((p) => p.participacaoId === bolao.minhaParticipacaoId);
  const euNoBolao = bolao.membros.find((m) => m.usuarioId === eu?.id);
  const jogosRestantes = Math.max(0, bolao.jogosQueCabem - bolao.jogosCadastrados);

  async function entrarNoBolao() {
    await participar.enviar(() => api(`pools/${id}/shares`, "POST"));
    await mutate();
  }

  const dados = (
    <Cartao>
      <TituloDoCartao
        acao={
          organiza ? (
            <LinkBotao href={`/boloes/${id}/editar`} variante="fantasma" className="px-2 text-xs">
              Editar
            </LinkBotao>
          ) : undefined
        }
      >
        Dados do bolão
      </TituloDoCartao>
      <dl className="divide-y divide-borda">
        <Linha rotulo="Loteria">{NOMES_DAS_LOTERIAS[bolao.loteria]}</Linha>
        <Linha rotulo="Concurso" forte>
          {bolao.concurso}
        </Linha>
        <Linha rotulo="Código">
          <span className="font-mono">{formatarCodigo(bolao.codigo)}</span>
        </Linha>
        <Linha rotulo="Dezenas por jogo">{bolao.dezenasPorJogo}</Linha>
        <Linha rotulo="Valor por pessoa">{formatarMoeda(bolao.valorPorPessoa)}</Linha>
        <Linha rotulo="Prazo para pagar">{formatarDataHora(bolao.prazoParaPagamento)}</Linha>
        <Linha rotulo="Prazo para jogos">{formatarDataHora(bolao.prazoParaJogos)}</Linha>
      </dl>
    </Cartao>
  );
  const arrecadacao = (
    <Cartao>
      <TituloDoCartao>Arrecadação</TituloDoCartao>
      <div className="mb-3 grid grid-cols-2 gap-2">
        <Destaque rotulo="Arrecadado" valor={bolao.arrecadado} moeda detalhe={plural(bolao.pagantes, "pagante", "pagantes")} />
        <Destaque
          rotulo="Jogos"
          valor={bolao.jogosCadastrados}
          de={bolao.jogosQueCabem}
          detalhe={jogosRestantes > 0 ? `cabem mais ${jogosRestantes}` : "sem espaço para mais"}
        />
      </div>
      <dl className="divide-y divide-borda">
        <Linha rotulo="Preço de cada jogo">{formatarMoeda(bolao.precoPorJogo)}</Linha>
        <Linha rotulo="Sobra após os jogos">{formatarMoeda(bolao.sobra)}</Linha>
        {bolao.valorDoPremio !== null && <Linha rotulo="Prêmio recebido" forte>{formatarMoeda(bolao.valorDoPremio)}</Linha>}
      </dl>
      {minha && bolao.aceitaJogos && (
        <LinkBotao href={`/boloes/${id}/jogos`} className="mt-3 w-full">
          Cadastrar jogos
        </LinkBotao>
      )}
    </Cartao>
  );
  const pessoas = <Pessoas bolao={bolao} aoMudar={() => mutate()} />;

  return (
    <div className="flex flex-col gap-4">
      <SemAtualizar erro={error} tentarDeNovo={() => mutate()} />
      {bolao.aceitaJogos && <ContagemRegressiva ate={bolao.prazoParaJogos} rotulo="Jogos fecham em" />}

      {organiza && <PedidosParaAprovar bolaoId={id} />}

      {!minha ? (
        <Cartao className="flex flex-col gap-3">
          <p className="font-medium">Você ainda não participa deste bolão.</p>
          <p className="text-sm text-suave">
            Cada pessoa paga {formatarMoeda(bolao.valorPorPessoa)} direto para o organizador (Pix). O app só registra quem pagou.
          </p>
          {participar.erro && <Aviso tom="erro">{participar.erro.message}</Aviso>}
          <Botao onClick={entrarNoBolao} carregando={participar.carregando} className="pulso-ouro">
            Participar do bolão
          </Botao>
        </Cartao>
      ) : minha.pagou ? (
        <Aviso tom="sucesso">Seu pagamento está confirmado. {bolao.aceitaJogos && "Cadastre seus jogos na aba Jogos."}</Aviso>
      ) : (
        <Aviso tom="alerta">
          Pague {formatarMoeda(bolao.valorPorPessoa)} ao organizador até {formatarDataHora(bolao.prazoParaPagamento)}. Ele marca aqui quando receber.
        </Aviso>
      )}

      <PixDoBolao bolao={bolao} faltaPagar={!!minha && !minha.pagou} aoMudar={() => mutate()} />

      {/* Quem organiza vem aqui para cobrar e convidar; quem participa, para ver os dados e os bilhetes. */}
      {organiza ? (
        <>
          <Convidar bolao={bolao} />
          {pessoas}
          {arrecadacao}
          <Bilhetes bolao={bolao} />
          {dados}
        </>
      ) : (
        <>
          {dados}
          {arrecadacao}
          <Bilhetes bolao={bolao} />
          {pessoas}
        </>
      )}
      {euNoBolao && bolao.meuPapel !== "Dono" && <SaidaDoBolao bolao={bolao} membro={euNoBolao} souEu />}
      {bolao.possoExcluir && <ExcluirBolao bolao={bolao} />}
    </div>
  );
}

function Destaque({ rotulo, valor, detalhe, moeda = false, de }: { rotulo: string; valor: number; detalhe: string; moeda?: boolean; de?: number }) {
  const animado = useContagem(valor);
  const proporcao = de ? Math.min(1, valor / de) : undefined;
  return (
    <div className="rounded-xl border border-borda bg-superficie-2 p-3">
      <p className="text-xs font-semibold tracking-wide text-suave uppercase">{rotulo}</p>
      <p className="tabular font-display text-2xl font-extrabold">
        {moeda ? formatarMoeda(animado) : Math.round(animado)}
        {de !== undefined && <span className="text-base font-bold text-suave"> / {de}</span>}
      </p>
      {proporcao !== undefined && (
        <div className="my-1.5 h-1.5 overflow-hidden rounded-full bg-borda" aria-hidden>
          <div
            className={`h-full rounded-full transition-[width] duration-700 ease-[var(--ease-mola)] ${proporcao >= 1 ? "bg-ouro-400" : "bg-marca-500"}`}
            style={{ width: `${proporcao * 100}%` }}
          />
        </div>
      )}
      <p className="text-xs text-suave">{detalhe}</p>
    </div>
  );
}
