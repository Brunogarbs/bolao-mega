"use client";

import { useParams } from "next/navigation";
import { api, useApi } from "@/lib/api";
import { formatarDataHora, formatarMoeda, plural } from "@/lib/formatos";
import { podeOrganizar, type Bolao, type Participante } from "@/lib/tipos";
import { useEnvio } from "@/lib/useEnvio";
import { ErroAoCarregar } from "@/components/Erro";
import { Aviso, Botao, Carregando, Cartao, Etiqueta, Linha, LinkBotao, TituloDoCartao } from "@/components/ui";

export function ResumoDoBolao() {
  const { id } = useParams<{ id: string }>();
  const { data: bolao, error, mutate } = useApi<Bolao>(`pools/${id}`);
  const participar = useEnvio();

  if (error) return <ErroAoCarregar erro={error} tentarDeNovo={() => mutate()} />;
  if (!bolao) return <Carregando />;

  const organiza = podeOrganizar(bolao.meuPapel);
  const minha = bolao.participantes.find((p) => p.participacaoId === bolao.minhaParticipacaoId);
  const jogosRestantes = Math.max(0, bolao.jogosQueCabem - bolao.jogosCadastrados);

  async function entrarNoBolao() {
    await participar.enviar(() => api(`pools/${id}/shares`, "POST"));
    await mutate();
  }

  return (
    <div className="flex flex-col gap-4">
      {!minha ? (
        <Cartao className="flex flex-col gap-3">
          <p className="font-medium">Você ainda não participa deste bolão.</p>
          <p className="text-sm text-suave">
            Cada pessoa paga {formatarMoeda(bolao.valorPorPessoa)} direto para o organizador (Pix). O app só registra quem pagou.
          </p>
          {participar.erro && <Aviso tom="erro">{participar.erro.message}</Aviso>}
          <Botao onClick={entrarNoBolao} carregando={participar.carregando}>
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

      <Cartao>
        <TituloDoCartao>Arrecadação</TituloDoCartao>
        <div className="mb-3 grid grid-cols-2 gap-2">
          <Destaque rotulo="Arrecadado" valor={formatarMoeda(bolao.arrecadado)} detalhe={`${plural(bolao.pagantes, "pagante", "pagantes")}`} />
          <Destaque
            rotulo="Jogos"
            valor={`${bolao.jogosCadastrados} de ${bolao.jogosQueCabem}`}
            detalhe={jogosRestantes > 0 ? `cabem mais ${jogosRestantes}` : "sem espaço para mais"}
          />
        </div>
        <dl className="divide-y divide-borda">
          <Linha rotulo="Preço de cada jogo">{formatarMoeda(bolao.precoPorJogo)}</Linha>
          <Linha rotulo="Sobra após os jogos">{formatarMoeda(bolao.sobra)}</Linha>
          <Linha rotulo="Prazo para pagar">{formatarDataHora(bolao.prazoParaPagamento)}</Linha>
          <Linha rotulo="Prazo para jogos">{formatarDataHora(bolao.prazoParaJogos)}</Linha>
          {bolao.valorDoPremio !== null && <Linha rotulo="Prêmio recebido" forte>{formatarMoeda(bolao.valorDoPremio)}</Linha>}
        </dl>
        {bolao.jogosParaAjuste > 0 && (
          <Aviso tom="alerta" className="mt-3">
            {plural(bolao.jogosParaAjuste, "jogo importado precisa", "jogos importados precisam")} de ajuste e não entra na conferência.
          </Aviso>
        )}
        {minha && bolao.aceitaJogos && (
          <LinkBotao href={`/boloes/${id}/jogos`} className="mt-3 w-full">
            Cadastrar jogos
          </LinkBotao>
        )}
      </Cartao>

      <Cartao>
        <TituloDoCartao>
          Participantes ({bolao.pagantes}/{bolao.participantes.length} pagos)
        </TituloDoCartao>
        {bolao.participantes.length === 0 ? (
          <p className="text-sm text-suave">Ninguém entrou ainda.</p>
        ) : (
          <ul className="divide-y divide-borda">
            {bolao.participantes.map((p) => (
              <LinhaDoParticipante key={p.participacaoId} bolaoId={id} participante={p} organiza={organiza} aoMudar={() => mutate()} />
            ))}
          </ul>
        )}
      </Cartao>
    </div>
  );
}

function Destaque({ rotulo, valor, detalhe }: { rotulo: string; valor: string; detalhe: string }) {
  return (
    <div className="rounded-xl bg-fundo p-3">
      <p className="text-xs text-suave">{rotulo}</p>
      <p className="tabular text-lg font-bold">{valor}</p>
      <p className="text-xs text-suave">{detalhe}</p>
    </div>
  );
}

function LinhaDoParticipante({
  bolaoId,
  participante: p,
  organiza,
  aoMudar,
}: {
  bolaoId: string;
  participante: Participante;
  organiza: boolean;
  aoMudar: () => void;
}) {
  const { carregando, erro, enviar } = useEnvio();

  async function alternarPagamento() {
    await enviar(() => api(`pools/${bolaoId}/shares/${p.participacaoId}`, "PATCH", { pago: !p.pagou }));
    aoMudar();
  }

  return (
    <li className="py-2.5">
      <div className="flex items-center justify-between gap-3">
        <div className="min-w-0">
          <p className="truncate font-medium">{p.nome}</p>
          {p.pagoEm && <p className="text-xs text-suave">pagou em {formatarDataHora(p.pagoEm)}</p>}
        </div>
        {organiza ? (
          <Botao variante={p.pagou ? "secundario" : "primario"} className="min-h-9 px-3 text-xs" carregando={carregando} onClick={alternarPagamento}>
            {p.pagou ? "Desmarcar" : "Marcar pago"}
          </Botao>
        ) : (
          <Etiqueta tom={p.pagou ? "verde" : "amarelo"}>{p.pagou ? "Pago" : "Pendente"}</Etiqueta>
        )}
      </div>
      {erro && <Aviso tom="erro" className="mt-2">{erro.message}</Aviso>}
    </li>
  );
}
