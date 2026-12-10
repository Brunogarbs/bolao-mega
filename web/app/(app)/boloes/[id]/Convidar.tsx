"use client";

import { useState } from "react";
import { api } from "@/lib/api";
import { formatarCodigo, formatarDataHora } from "@/lib/formatos";
import type { Bolao, Convite } from "@/lib/tipos";
import { useEnvio } from "@/lib/useEnvio";
import { CartaoRecolhivel } from "@/components/CartaoRecolhivel";
import { Aviso, Botao } from "@/components/ui";
import { ConvidarPorNome } from "./ConvidarPorNome";

export function Convidar({ bolao }: { bolao: Bolao }) {
  const [convite, setConvite] = useState<Convite | null>(null);
  const [copiado, setCopiado] = useState(false);
  const { carregando, erro, enviar } = useEnvio();

  async function gerar() {
    setCopiado(false);
    const novo = await enviar(() => api<Convite>(`pools/${bolao.id}/invites`, "POST", {}));
    if (novo) setConvite(novo);
  }

  async function compartilhar() {
    if (!convite) return;
    if (navigator.share) {
      await navigator.share({ title: bolao.nome, text: `Entre no bolão ${bolao.nome}:`, url: convite.link }).catch(() => undefined);
    } else {
      await navigator.clipboard.writeText(convite.link);
      setCopiado(true);
    }
  }

  return (
    // Aberto enquanto o bolão só tem quem criou: convidar é o próximo passo.
    <CartaoRecolhivel titulo="Convidar amigos" abertoNoInicio={bolao.membros.length < 2}>
      <ConvidarPorNome bolaoId={bolao.id} />
      <div className="picote my-5" />
      {erro && <Aviso tom="erro" className="mb-3">{erro.message}</Aviso>}
      {convite ? (
        <div className="flex flex-col gap-3">
          <p className="surgir rounded-xl bg-fundo px-3 py-2 font-mono text-sm break-all">{convite.link}</p>
          <p className="text-xs text-suave">Vale até {formatarDataHora(convite.expiraEm)}. Quem abrir o link entra no bolão.</p>
          <div className="flex gap-2">
            <Botao className="flex-1" onClick={compartilhar}>
              {copiado ? "Link copiado!" : "Compartilhar link"}
            </Botao>
            <Botao variante="secundario" onClick={gerar} carregando={carregando}>
              Gerar outro
            </Botao>
          </div>
        </div>
      ) : (
        <div className="flex flex-col gap-3">
          <p className="text-sm text-suave">Ou gere um link e mande no WhatsApp da turma.</p>
          <Botao variante="secundario" onClick={gerar} carregando={carregando}>
            Gerar link de convite
          </Botao>
        </div>
      )}
      <div className="picote my-5" />
      <p className="text-sm text-suave">
        Ou passe o código <strong className="font-mono whitespace-nowrap text-texto">{formatarCodigo(bolao.codigo)}</strong>: a pessoa acha o bolão em
        “Buscar bolão”, pede para entrar e você aprova.
        {!bolao.apareceNaBusca && " Pelo nome, este bolão não aparece na busca; dá para mudar em Editar."}
      </p>
    </CartaoRecolhivel>
  );
}
