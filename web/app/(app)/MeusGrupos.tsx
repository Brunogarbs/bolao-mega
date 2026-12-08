"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useState } from "react";
import { api, useApi } from "@/lib/api";
import type { GrupoResumo } from "@/lib/tipos";
import { plural } from "@/lib/formatos";
import { useEnvio } from "@/lib/useEnvio";
import { ErroAoCarregar } from "@/components/Erro";
import { Botao, Campo, Carregando, Cartao, Etiqueta, Vazio } from "@/components/ui";

export function MeusGrupos() {
  const { data: grupos, error, mutate } = useApi<GrupoResumo[]>("groups");
  const router = useRouter();
  const [criando, setCriando] = useState(false);
  const [nome, setNome] = useState("");
  const { carregando, erro, enviar } = useEnvio();

  async function criar(e: React.FormEvent) {
    e.preventDefault();
    const grupo = await enviar(() => api<GrupoResumo>("groups", "POST", { nome }));
    if (grupo) router.push(`/grupos/${grupo.id}`);
  }

  if (error) return <ErroAoCarregar erro={error} tentarDeNovo={() => mutate()} />;
  if (!grupos) return <Carregando />;

  return (
    <div className="flex flex-col gap-4">
      <div className="flex items-center justify-between">
        <h1 className="text-xl font-bold">Meus grupos</h1>
        {!criando && <Botao onClick={() => setCriando(true)}>Novo grupo</Botao>}
      </div>

      {criando && (
        <Cartao>
          <form onSubmit={criar} className="flex flex-col gap-3" noValidate>
            <Campo
              id="nome"
              rotulo="Nome do grupo"
              placeholder="Ex.: Amigos do trabalho"
              autoFocus
              value={nome}
              onChange={(e) => setNome(e.target.value)}
              erro={erro?.campo("nome") ?? (erro && !erro.campo("nome") ? erro.message : undefined)}
            />
            <div className="flex gap-2">
              <Botao type="submit" carregando={carregando} className="flex-1">
                Criar grupo
              </Botao>
              <Botao variante="secundario" onClick={() => setCriando(false)}>
                Cancelar
              </Botao>
            </div>
          </form>
        </Cartao>
      )}

      {grupos.length === 0 && !criando ? (
        <Vazio titulo="Você ainda não está em nenhum grupo.">Crie um grupo ou peça o link de convite a quem organiza o bolão.</Vazio>
      ) : (
        <ul className="flex flex-col gap-2">
          {grupos.map((g) => (
            <li key={g.id}>
              <Link
                href={`/grupos/${g.id}`}
                className="flex items-center justify-between gap-3 rounded-2xl border border-borda bg-superficie p-4 shadow-sm transition-colors hover:border-marca-500"
              >
                <div>
                  <p className="font-semibold">{g.nome}</p>
                  <p className="text-sm text-suave">{plural(g.membros, "membro", "membros")}</p>
                </div>
                <Etiqueta tom={g.meuPapel === "Membro" ? "neutro" : "verde"}>{g.meuPapel}</Etiqueta>
              </Link>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
