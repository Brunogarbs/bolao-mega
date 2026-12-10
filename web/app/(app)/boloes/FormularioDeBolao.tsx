"use client";

import { useState, type ReactNode } from "react";
import { apostasSimples, MAIOR_JOGO, MENOR_JOGO } from "@/lib/combinatoria";
import { deInputDataHora, paraInputDataHora } from "@/lib/formatos";
import type { Bolao, Loteria } from "@/lib/tipos";
import { useEnvio } from "@/lib/useEnvio";
import { CampoMoeda } from "@/components/CampoMoeda";
import { Formulario } from "@/components/Formulario";
import { Aviso, Botao, Campo, Cartao, TituloDoCartao } from "@/components/ui";

const TAMANHOS = Array.from({ length: MAIOR_JOGO - MENOR_JOGO + 1 }, (_, i) => MENOR_JOGO + i);

function emDias(dias: number, hora: number) {
  const data = new Date();
  data.setDate(data.getDate() + dias);
  data.setHours(hora, 0, 0, 0);
  return paraInputDataHora(data);
}

/** O campo não mostra segundos: prazo que não foi mexido volta exatamente como veio, para a Api não ver mudança. */
function prazoParaEnviar(digitado: string, original?: string) {
  if (!digitado) return null;
  if (original && digitado === paraInputDataHora(new Date(original))) return original;
  return deInputDataHora(digitado);
}

export interface DadosDoBolao {
  nome: string;
  loteria: Loteria;
  concurso: number | null;
  dezenasPorJogo: number;
  valorPorPessoa: number | null;
  prazoParaJogos: string | null;
  prazoParaPagamento: string | null;
  apareceNaBusca: boolean;
}

/** Cria (sem `bolao`) ou edita. O que já foi combinado aparece travado; quem garante é a Api. */
export function FormularioDeBolao({
  titulo,
  acao,
  bolao,
  salvar,
  cancelar,
}: {
  titulo?: string;
  acao: string;
  bolao?: Bolao;
  salvar: (dados: DadosDoBolao) => Promise<void>;
  cancelar?: ReactNode;
}) {
  const [nome, setNome] = useState(bolao?.nome ?? "");
  const [loteria, setLoteria] = useState<Loteria>(bolao?.loteria ?? "MegaSena");
  const [concurso, setConcurso] = useState(bolao ? String(bolao.concurso) : "");
  const [dezenasPorJogo, setDezenasPorJogo] = useState(bolao?.dezenasPorJogo ?? 6);
  const [valor, setValor] = useState<number | null>(bolao?.valorPorPessoa ?? 50);
  const [prazoParaPagamento, setPrazoParaPagamento] = useState(() => (bolao ? paraInputDataHora(new Date(bolao.prazoParaPagamento)) : emDias(2, 12)));
  const [prazoParaJogos, setPrazoParaJogos] = useState(() => (bolao ? paraInputDataHora(new Date(bolao.prazoParaJogos)) : emDias(2, 18)));
  const [apareceNaBusca, setApareceNaBusca] = useState(bolao?.apareceNaBusca ?? false);
  const temJogos = (bolao?.jogosCadastrados ?? 0) > 0;
  const temPagantes = (bolao?.pagantes ?? 0) > 0;
  const { carregando, erro, enviar } = useEnvio();

  async function aoEnviar(e: React.FormEvent) {
    e.preventDefault();
    await enviar(() =>
      salvar({
        nome,
        loteria,
        concurso: concurso ? Number(concurso) : null,
        dezenasPorJogo,
        valorPorPessoa: valor,
        prazoParaJogos: prazoParaEnviar(prazoParaJogos, bolao?.prazoParaJogos),
        prazoParaPagamento: prazoParaEnviar(prazoParaPagamento, bolao?.prazoParaPagamento),
        apareceNaBusca,
      }),
    );
  }

  const semCampos = erro && Object.keys(erro.campos).length === 0;

  return (
      <Cartao>
        {titulo && <TituloDoCartao>{titulo}</TituloDoCartao>}
        <Formulario erro={erro} onSubmit={aoEnviar} className="flex flex-col gap-4">
          <Campo id="nome" rotulo="Nome" placeholder="Ex.: Mega de sábado" value={nome} onChange={(e) => setNome(e.target.value)} erro={erro?.campo("nome")} />

          <fieldset className="flex flex-col gap-1.5">
            <legend className="mb-1.5 text-sm font-medium">Loteria</legend>
            <div className="grid grid-cols-2 gap-2">
              {(["MegaSena", "MegaDaVirada"] as const).map((l) => (
                <label
                  key={l}
                  className="flex min-h-11 cursor-pointer items-center justify-center rounded-xl border border-contorno text-sm font-medium has-focus-visible:outline-2 has-focus-visible:outline-offset-2 has-focus-visible:outline-marca-500 has-checked:border-marca-600 has-checked:bg-marca-50 has-checked:text-marca-800 dark:has-checked:bg-marca-900/40 dark:has-checked:text-marca-100"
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
            ajuda="O número do sorteio que está no bilhete. É por ele que o resultado é buscado."
          />

          <div className="flex flex-col gap-1.5">
            <label htmlFor="dezenasPorJogo" className="text-sm font-medium">
              Dezenas por jogo
            </label>
            <select
              id="dezenasPorJogo"
              value={dezenasPorJogo}
              disabled={temJogos}
              onChange={(e) => setDezenasPorJogo(Number(e.target.value))}
              className="min-h-11 rounded-xl border border-contorno bg-superficie px-3 text-base disabled:opacity-60"
            >
              {TAMANHOS.map((n) => (
                <option key={n} value={n}>
                  {n} dezenas{n > 6 ? ` (= ${apostasSimples(n).toLocaleString("pt-BR")} apostas simples)` : ""}
                </option>
              ))}
            </select>
            <p className="text-sm text-suave">
              {temJogos
                ? "Não dá para mudar: o bolão já tem jogos."
                : "Todos os jogos do bolão terão esse tamanho. O preço do jogo é calculado pela tabela da Caixa."}
            </p>
          </div>

          <CampoMoeda
            id="valorPorPessoa"
            rotulo="Valor por pessoa"
            valor={valor}
            aoMudar={setValor}
            erro={erro?.campo("valorPorPessoa")}
            disabled={temPagantes}
            ajuda={temPagantes ? "Não dá para mudar: já tem gente que pagou." : "Todos pagam o mesmo valor."}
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
          <label className="flex min-h-11 cursor-pointer items-start gap-3 rounded-xl border border-borda p-3">
            <input
              type="checkbox"
              checked={apareceNaBusca}
              onChange={(e) => setApareceNaBusca(e.target.checked)}
              className="mt-0.5 size-5 shrink-0 accent-marca-600"
            />
            <span className="text-sm">
              <span className="block font-semibold">Aparecer na busca pelo nome</span>
              <span className="text-suave">
                Qualquer pessoa com conta vê o nome do bolão, o seu nome e o valor, e pode pedir para entrar. Só entra quem um organizador aprovar.
              </span>
            </span>
          </label>
          {semCampos && <Aviso tom="erro">{erro.message}</Aviso>}
          <div className="flex gap-2">
            <Botao type="submit" className="flex-1" carregando={carregando}>
              {acao}
            </Botao>
            {cancelar}
          </div>
        </Formulario>
      </Cartao>
  );
}
