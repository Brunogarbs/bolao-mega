"use client";

import { useState } from "react";
import { api, useApi } from "@/lib/api";
import { formatarMoeda } from "@/lib/formatos";
import type { Bolao, Pix, TipoDeChavePix } from "@/lib/tipos";
import { useApiUsuario } from "@/lib/useUsuario";
import { useEnvio } from "@/lib/useEnvio";
import { Formulario } from "@/components/Formulario";
import { CartaoRecolhivel } from "@/components/CartaoRecolhivel";
import { Aviso, Botao, Campo, Cartao, TituloDoCartao } from "@/components/ui";

const TIPOS: Record<TipoDeChavePix, { nome: string; exemplo: string; teclado: "tel" | "numeric" | "email" | "text" }> = {
  Celular: { nome: "Celular", exemplo: "(11) 98765-4321", teclado: "tel" },
  Cpf: { nome: "CPF", exemplo: "000.000.000-00", teclado: "numeric" },
  Email: { nome: "E-mail", exemplo: "voce@exemplo.com", teclado: "email" },
  Aleatoria: { nome: "Chave aleatória", exemplo: "123e4567-e12b-…", teclado: "text" },
  Cnpj: { nome: "CNPJ", exemplo: "00.000.000/0001-00", teclado: "text" },
};

/** Para quem falta pagar: copiar o Pix. Para quem criou o bolão: informar ou trocar a chave. */
export function PixDoBolao({ bolao, faltaPagar, aoMudar }: { bolao: Bolao; faltaPagar: boolean; aoMudar: () => Promise<unknown> }) {
  const [editando, setEditando] = useState(false);
  // Depois de salvar, o cartão fica aberto para a pessoa conferir a chave.
  const [salvou, setSalvou] = useState(false);
  const souDono = bolao.meuPapel === "Dono";
  const { data: pix, error, mutate } = useApi<Pix>(bolao.temPix && (faltaPagar || souDono) ? `pools/${bolao.id}/pix` : null);

  if (!souDono && (!faltaPagar || !bolao.temPix)) return null;

  async function depoisDeMudar() {
    setSalvou(true);
    await aoMudar();
    await mutate();
    setEditando(false);
  }

  // Quem criou e já pagou (ou só organiza) raramente precisa rever a chave: fica recolhida.
  if (bolao.temPix && !faltaPagar)
    return (
      <CartaoRecolhivel titulo="Pix para receber" abrir="Ver" abertoNoInicio={salvou}>
        {editando ? (
          <FormularioDoPix bolao={bolao} pix={pix} aoSalvar={depoisDeMudar} cancelar={() => setEditando(false)} />
        ) : pix ? (
          <div className="flex flex-col gap-3">
            <Pagamento pix={pix} />
            <Botao variante="fantasma" onClick={() => setEditando(true)}>
              Trocar chave
            </Botao>
          </div>
        ) : error ? (
          <Aviso tom="erro">{error.message}</Aviso>
        ) : (
          <div className="esqueleto h-24 rounded-xl" />
        )}
      </CartaoRecolhivel>
    );

  return (
    <Cartao>
      <TituloDoCartao
        acao={
          souDono && bolao.temPix && !editando ? (
            <Botao variante="fantasma" className="px-2 text-xs" onClick={() => setEditando(true)}>
              Trocar chave
            </Botao>
          ) : undefined
        }
      >
        {faltaPagar && bolao.temPix ? "Pagar com Pix" : "Pix para receber"}
      </TituloDoCartao>

      {editando ? (
        <FormularioDoPix bolao={bolao} pix={pix} aoSalvar={depoisDeMudar} cancelar={() => setEditando(false)} />
      ) : !bolao.temPix ? (
        <div className="flex flex-col gap-3">
          <p className="text-sm text-suave">Informe sua chave e cada pessoa copia o Pix já com o valor de {formatarMoeda(bolao.valorPorPessoa)}.</p>
          <Botao variante="secundario" onClick={() => setEditando(true)}>
            Informar chave Pix
          </Botao>
        </div>
      ) : pix ? (
        <Pagamento pix={pix} />
      ) : error ? (
        <Aviso tom="erro">{error.message}</Aviso>
      ) : (
        <div className="esqueleto h-24 rounded-xl" />
      )}
    </Cartao>
  );
}

function Pagamento({ pix }: { pix: Pix }) {
  return (
    <div className="flex flex-col gap-3">
      <dl className="text-sm">
        <div className="flex justify-between gap-3 py-1">
          <dt className="text-suave">Valor</dt>
          <dd className="tabular font-bold">{formatarMoeda(pix.valor)}</dd>
        </div>
        <div className="flex justify-between gap-3 py-1">
          <dt className="shrink-0 text-suave">Quem recebe</dt>
          <dd className="min-w-0 text-right font-semibold break-words">{pix.recebedor}</dd>
        </div>
        <div className="flex justify-between gap-3 py-1">
          <dt className="shrink-0 text-suave">Chave ({TIPOS[pix.tipo].nome})</dt>
          <dd className="min-w-0 text-right break-all">{pix.chave}</dd>
        </div>
      </dl>
      <BotaoDeCopiar texto={pix.copiaECola} rotulo="Copiar código Pix" copiado="Copiado! Cole no app do banco" />
      <BotaoDeCopiar texto={pix.chave} rotulo="Copiar só a chave" copiado="Chave copiada!" variante="secundario" />
      <p className="text-xs text-suave">
        Antes de confirmar no banco, veja se aparece o nome de quem deve receber. O dinheiro vai direto para a pessoa; o organizador marca aqui quando receber.
      </p>
    </div>
  );
}

function BotaoDeCopiar({
  texto,
  rotulo,
  copiado,
  variante = "primario",
}: {
  texto: string;
  rotulo: string;
  copiado: string;
  variante?: "primario" | "secundario";
}) {
  const [situacao, setSituacao] = useState<"parado" | "copiado" | "falhou">("parado");

  async function copiar() {
    try {
      await navigator.clipboard.writeText(texto);
      setSituacao("copiado");
      setTimeout(() => setSituacao("parado"), 3000);
    } catch {
      setSituacao("falhou");
    }
  }

  return (
    <>
      <Botao variante={variante} onClick={copiar}>
        <span aria-live="polite">{situacao === "copiado" ? copiado : rotulo}</span>
      </Botao>
      {situacao === "falhou" && (
        <div className="text-xs text-suave">
          Não deu para copiar sozinho. Selecione e copie:
          <p className="mt-1 rounded-xl bg-fundo px-3 py-2 font-mono break-all text-texto select-all">{texto}</p>
        </div>
      )}
    </>
  );
}

function FormularioDoPix({ bolao, pix, aoSalvar, cancelar }: { bolao: Bolao; pix?: Pix; aoSalvar: () => Promise<void>; cancelar: () => void }) {
  const eu = useApiUsuario();
  const [tipo, setTipo] = useState<TipoDeChavePix>(pix?.tipo ?? "Celular");
  const [chave, setChave] = useState(pix?.chave ?? "");
  const [recebedor, setRecebedor] = useState(pix?.recebedor ?? eu?.nome ?? "");
  const gravacao = useEnvio();
  const remocao = useEnvio();
  const erro = gravacao.erro ?? remocao.erro;

  async function salvar(e: React.FormEvent) {
    e.preventDefault();
    const ok = await gravacao.enviar(async () => {
      await api(`pools/${bolao.id}/pix`, "PUT", { tipo, chave, recebedor });
      return true;
    });
    if (ok) await aoSalvar();
  }

  async function remover() {
    const ok = await remocao.enviar(async () => {
      await api(`pools/${bolao.id}/pix`, "DELETE");
      return true;
    });
    if (ok) await aoSalvar();
  }

  return (
    <Formulario erro={erro} onSubmit={salvar} className="flex flex-col gap-4">
      <div className="flex flex-col gap-1.5">
        <label htmlFor="tipoDaChave" className="text-sm font-semibold">
          Tipo da chave
        </label>
        <select
          id="tipoDaChave"
          value={tipo}
          onChange={(e) => {
            setTipo(e.target.value as TipoDeChavePix);
            setChave("");
          }}
          className="min-h-11 rounded-xl border border-contorno bg-superficie px-3 text-base"
        >
          {Object.entries(TIPOS).map(([valor, t]) => (
            <option key={valor} value={valor}>
              {t.nome}
            </option>
          ))}
        </select>
      </div>
      <Campo
        id="chavePix"
        rotulo="Chave Pix"
        inputMode={TIPOS[tipo].teclado}
        placeholder={TIPOS[tipo].exemplo}
        autoCapitalize="none"
        autoCorrect="off"
        autoComplete="off"
        spellCheck={false}
        maxLength={77}
        value={chave}
        onChange={(e) => setChave(e.target.value)}
        erro={gravacao.erro?.campo("chave")}
        ajuda="Todas as pessoas do bolão podem ver esta chave. Se não quiser mostrar CPF ou celular, use uma chave aleatória."
      />
      <Campo
        id="recebedor"
        rotulo="Nome de quem recebe"
        maxLength={100}
        value={recebedor}
        onChange={(e) => setRecebedor(e.target.value)}
        erro={gravacao.erro?.campo("recebedor")}
        ajuda="Como aparece no banco, para as pessoas conferirem."
      />
      {erro && Object.keys(erro.campos).length === 0 && <Aviso tom="erro">{erro.message}</Aviso>}
      <div className="flex gap-2">
        <Botao type="submit" className="flex-1" carregando={gravacao.carregando} disabled={remocao.carregando}>
          Salvar chave
        </Botao>
        <Botao variante="secundario" onClick={cancelar}>
          Cancelar
        </Botao>
      </div>
      {bolao.temPix && (
        <Botao variante="fantasma" className="text-red-700 dark:text-red-300" carregando={remocao.carregando} disabled={gravacao.carregando} onClick={remover}>
          Tirar o Pix do bolão
        </Botao>
      )}
    </Formulario>
  );
}
