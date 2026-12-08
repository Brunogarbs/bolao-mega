"use client";

import { useParams, useRouter } from "next/navigation";
import { useState } from "react";
import { api } from "@/lib/api";
import { apostasSimples, MAIOR_JOGO, MENOR_JOGO } from "@/lib/combinatoria";
import { deInputDataHora, lerMoeda, paraInputDataHora } from "@/lib/formatos";
import type { Loteria } from "@/lib/tipos";
import { useEnvio } from "@/lib/useEnvio";
import { Voltar } from "@/components/Cabecalho";
import { Aviso, Botao, Campo, Cartao } from "@/components/ui";

const TAMANHOS = Array.from({ length: MAIOR_JOGO - MENOR_JOGO + 1 }, (_, i) => MENOR_JOGO + i);

function emDias(dias: number, hora: number) {
  const data = new Date();
  data.setDate(data.getDate() + dias);
  data.setHours(hora, 0, 0, 0);
  return paraInputDataHora(data);
}

export function FormularioDeBolao() {
  const { id: grupoId } = useParams<{ id: string }>();
  const router = useRouter();
  const [nome, setNome] = useState("");
  const [loteria, setLoteria] = useState<Loteria>("MegaSena");
  const [concurso, setConcurso] = useState("");
  const [dezenasPorJogo, setDezenasPorJogo] = useState(6);
  const [valor, setValor] = useState("50,00");
  const [prazoParaPagamento, setPrazoParaPagamento] = useState(() => emDias(2, 12));
  const [prazoParaJogos, setPrazoParaJogos] = useState(() => emDias(2, 18));
  const { carregando, erro, enviar } = useEnvio();

  async function criar(e: React.FormEvent) {
    e.preventDefault();
    const criado = await enviar(() =>
      api<{ id: string }>(`groups/${grupoId}/pools`, "POST", {
        nome,
        loteria,
        concurso: concurso ? Number(concurso) : null,
        dezenasPorJogo,
        valorPorPessoa: lerMoeda(valor),
        prazoParaJogos: prazoParaJogos ? deInputDataHora(prazoParaJogos) : null,
        prazoParaPagamento: prazoParaPagamento ? deInputDataHora(prazoParaPagamento) : null,
      }),
    );
    if (criado) router.replace(`/boloes/${criado.id}`);
  }

  const semCampos = erro && Object.keys(erro.campos).length === 0;

  return (
    <div className="flex flex-col gap-4">
      <div>
        <Voltar href={`/grupos/${grupoId}`}>Grupo</Voltar>
        <h1 className="text-xl font-bold">Novo bolão</h1>
      </div>
      <Cartao>
        <form onSubmit={criar} className="flex flex-col gap-4" noValidate>
          {semCampos && <Aviso tom="erro">{erro.message}</Aviso>}
          <Campo id="nome" rotulo="Nome" placeholder="Ex.: Mega de sábado" value={nome} onChange={(e) => setNome(e.target.value)} erro={erro?.campo("nome")} />

          <fieldset className="flex flex-col gap-1.5">
            <legend className="mb-1.5 text-sm font-medium">Loteria</legend>
            <div className="grid grid-cols-2 gap-2">
              {(["MegaSena", "MegaDaVirada"] as const).map((l) => (
                <label
                  key={l}
                  className="flex min-h-11 cursor-pointer items-center justify-center rounded-xl border border-borda text-sm font-medium has-checked:border-marca-600 has-checked:bg-marca-50 has-checked:text-marca-800 dark:has-checked:bg-marca-900/40 dark:has-checked:text-marca-100"
                >
                  <input type="radio" name="loteria" value={l} checked={loteria === l} onChange={() => setLoteria(l)} className="sr-only" />
                  {l === "MegaSena" ? "Mega-Sena" : "Mega da Virada"}
                </label>
              ))}
            </div>
          </fieldset>

          <Campo
            id="concurso"
            rotulo="Concurso"
            inputMode="numeric"
            placeholder="Ex.: 2950"
            value={concurso}
            onChange={(e) => setConcurso(e.target.value.replace(/\D/g, ""))}
            erro={erro?.campo("concurso")}
          />

          <div className="flex flex-col gap-1.5">
            <label htmlFor="dezenasPorJogo" className="text-sm font-medium">
              Dezenas por jogo
            </label>
            <select
              id="dezenasPorJogo"
              value={dezenasPorJogo}
              onChange={(e) => setDezenasPorJogo(Number(e.target.value))}
              className="min-h-11 rounded-xl border border-borda bg-superficie px-3 text-base"
            >
              {TAMANHOS.map((n) => (
                <option key={n} value={n}>
                  {n} dezenas{n > 6 ? ` (= ${apostasSimples(n).toLocaleString("pt-BR")} apostas simples)` : ""}
                </option>
              ))}
            </select>
            <p className="text-sm text-suave">Todos os jogos do bolão terão esse tamanho. O preço do jogo é calculado pela tabela da Caixa.</p>
          </div>

          <Campo
            id="valorPorPessoa"
            rotulo="Valor por pessoa (R$)"
            inputMode="decimal"
            value={valor}
            onChange={(e) => setValor(e.target.value)}
            erro={erro?.campo("valorPorPessoa")}
            ajuda="Todos pagam o mesmo valor."
          />
          <Campo
            id="prazoParaPagamento"
            rotulo="Prazo para pagar"
            type="datetime-local"
            value={prazoParaPagamento}
            onChange={(e) => setPrazoParaPagamento(e.target.value)}
            erro={erro?.campo("prazoParaPagamento")}
          />
          <Campo
            id="prazoParaJogos"
            rotulo="Prazo para cadastrar jogos"
            type="datetime-local"
            value={prazoParaJogos}
            onChange={(e) => setPrazoParaJogos(e.target.value)}
            erro={erro?.campo("prazoParaJogos")}
            ajuda="Depois disso ninguém cadastra nem altera jogos. Deixe tempo para registrar as apostas na lotérica."
          />
          <Botao type="submit" carregando={carregando}>
            Criar bolão
          </Botao>
        </form>
      </Cartao>
    </div>
  );
}
