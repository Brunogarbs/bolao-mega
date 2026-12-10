"use client";

import { useParams } from "next/navigation";
import { useState } from "react";
import { api, useApi, useApiOuNada } from "@/lib/api";
import { erroQueImpede } from "@/lib/erros";
import { formatarDataHora, formatarMoeda, plural } from "@/lib/formatos";
import { podeOrganizar, type Bolao, type Rateio } from "@/lib/tipos";
import { useContagem } from "@/lib/useContagem";
import { useEnvio } from "@/lib/useEnvio";
import { CampoMoeda } from "@/components/CampoMoeda";
import { Chuva } from "@/components/efeitos";
import { ErroAoCarregar, SemAtualizar } from "@/components/Erro";
import { Formulario } from "@/components/Formulario";
import { Aviso, Botao, Carregando, Cartao, Etiqueta, Linha, TituloDoCartao, Vazio } from "@/components/ui";

export function RateioDoBolao() {
  const { id } = useParams<{ id: string }>();
  const bolao = useApi<Bolao>(`pools/${id}`);
  const rateio = useApiOuNada<Rateio>(`pools/${id}/split`, "premio_nao_informado");
  const [alterando, setAlterando] = useState(false);
  // Conta quantas vezes o prêmio foi salvo nesta visita: cada uma solta uma chuva de papel picado.
  const [festas, setFestas] = useState(0);

  const recarregar = () => void (bolao.mutate(), rateio.mutate());
  const erro = erroQueImpede(bolao.error, bolao.data) ?? erroQueImpede(rateio.error, rateio.data);
  if (erro) return <ErroAoCarregar erro={erro} tentarDeNovo={recarregar} />;
  if (!bolao.data || rateio.data === undefined) return <Carregando />;

  const organiza = podeOrganizar(bolao.data.meuPapel);
  const aoInformar = async () => {
    setAlterando(false);
    setFestas((f) => f + 1);
    await Promise.all([rateio.mutate(), bolao.mutate()]);
  };

  const semAtualizar = <SemAtualizar erro={bolao.error ?? rateio.error} tentarDeNovo={recarregar} />;
  if (!rateio.data)
    return (
      <div className="flex flex-col gap-4">
        {semAtualizar}
        <Vazio titulo="O valor do prêmio ainda não foi informado.">
          {organiza ? "Se o bolão foi premiado, informe abaixo o valor que caiu na conta." : "Quando o organizador informar o prêmio, a divisão aparece aqui."}
        </Vazio>
        {organiza && <InformarPremio bolaoId={id} aoInformar={aoInformar} />}
      </div>
    );

  const r = rateio.data;
  return (
    <div className="flex flex-col gap-4">
      {semAtualizar}
      {festas > 0 && r.valorTotalRecebido > 0 && <Chuva key={festas} />}
      <Cartao>
        <TituloDoCartao
          acao={
            organiza && !alterando ? (
              <Botao variante="fantasma" className="min-h-9 px-2 text-xs" onClick={() => setAlterando(true)}>
                Alterar prêmio
              </Botao>
            ) : undefined
          }
        >
          Divisão do prêmio
        </TituloDoCartao>
        <ValorPorPessoa valor={r.valorPorPessoa} />
        <div className="picote my-3" />
        <dl className="divide-y divide-borda">
          <Linha rotulo="Prêmio recebido">{formatarMoeda(r.valorTotalRecebido)}</Linha>
          <Linha rotulo="Pagantes">{r.pagantes}</Linha>
          <Linha rotulo="Sobra (centavos que não dividem)">{formatarMoeda(r.sobra)}</Linha>
        </dl>
      </Cartao>

      {alterando && <InformarPremio bolaoId={id} inicial={r.valorTotalRecebido} aoInformar={aoInformar} aoCancelar={() => setAlterando(false)} />}

      <Cartao>
        <TituloDoCartao>
          Repasses ({r.partes.filter((p) => p.recebidoEm).length}/{r.partes.length} feitos)
        </TituloDoCartao>
        <ul className="divide-y divide-borda">
          {r.partes.map((p) => (
            <LinhaDoRepasse key={p.participacaoId} bolaoId={id} parte={p} organiza={organiza} aoMudar={() => rateio.mutate()} />
          ))}
        </ul>
      </Cartao>

      {r.naoPagantes.length > 0 && (
        <Aviso tom="alerta">
          Sem direito ao prêmio por não terem pago: {r.naoPagantes.map((n) => n.nome).join(", ")} ({plural(r.naoPagantes.length, "pessoa", "pessoas")}).
        </Aviso>
      )}
      <p className="text-xs text-suave">{r.aviso}</p>
    </div>
  );
}

function ValorPorPessoa({ valor }: { valor: number }) {
  const animado = useContagem(valor, 1100);
  return (
    <div className="py-2 text-center">
      <p className="text-xs font-semibold tracking-widest text-suave uppercase">Cada pessoa recebe</p>
      <p className="tabular font-display text-4xl font-extrabold text-marca-700 dark:text-marca-300">{formatarMoeda(animado)}</p>
    </div>
  );
}

function LinhaDoRepasse({
  bolaoId,
  parte,
  organiza,
  aoMudar,
}: {
  bolaoId: string;
  parte: Rateio["partes"][number];
  organiza: boolean;
  aoMudar: () => void;
}) {
  const { carregando, erro, enviar } = useEnvio();
  const recebeu = parte.recebidoEm !== null;

  async function alternar() {
    await enviar(() => api(`pools/${bolaoId}/split/${parte.participacaoId}`, "PATCH", { recebeu: !recebeu }));
    aoMudar();
  }

  return (
    <li className="py-2.5">
      <div className="flex items-center justify-between gap-3">
        <div className="min-w-0">
          <p className="truncate font-medium">{parte.nome}</p>
          <p className="tabular text-sm text-suave">
            {formatarMoeda(parte.valor)}
            {parte.recebidoEm && ` · repassado em ${formatarDataHora(parte.recebidoEm)}`}
          </p>
        </div>
        {organiza ? (
          <Botao variante={recebeu ? "secundario" : "primario"} className="min-h-9 px-3 text-xs" carregando={carregando} onClick={alternar}>
            {recebeu ? "Desfazer" : "Marcar repassado"}
          </Botao>
        ) : (
          <Etiqueta tom={recebeu ? "verde" : "amarelo"}>{recebeu ? "Repassado" : "A receber"}</Etiqueta>
        )}
      </div>
      {erro && <Aviso tom="erro" className="mt-2">{erro.message}</Aviso>}
    </li>
  );
}

function InformarPremio({
  bolaoId,
  inicial,
  aoInformar,
  aoCancelar,
}: {
  bolaoId: string;
  inicial?: number;
  aoInformar: () => Promise<unknown>;
  aoCancelar?: () => void;
}) {
  const [valor, setValor] = useState<number | null>(inicial ?? null);
  const { carregando, erro, enviar } = useEnvio();

  async function informar(e: React.FormEvent) {
    e.preventDefault();
    const ok = await enviar(async () => {
      await api(`pools/${bolaoId}/prize`, "PUT", { valor: valor });
      return true;
    });
    if (ok) await aoInformar();
  }

  return (
    <Cartao>
      <Formulario erro={erro} onSubmit={informar} className="flex flex-col gap-3">
        <CampoMoeda
          id="valor"
          rotulo="Valor total recebido"
          valor={valor}
          aoMudar={setValor}
          erro={erro?.campo("valor")}
          ajuda="Valor líquido que caiu na conta, já descontado o imposto retido pela Caixa."
        />
        {erro && !erro.campo("valor") && <Aviso tom="erro">{erro.message}</Aviso>}
        <div className="flex gap-2">
          <Botao type="submit" className="flex-1" carregando={carregando}>
            Salvar prêmio
          </Botao>
          {aoCancelar && (
            <Botao variante="secundario" onClick={aoCancelar}>
              Cancelar
            </Botao>
          )}
        </div>
      </Formulario>
    </Cartao>
  );
}
