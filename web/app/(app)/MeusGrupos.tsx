"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useState } from "react";
import { api, useApi } from "@/lib/api";
import type { GrupoResumo, Usuario } from "@/lib/tipos";
import { plural } from "@/lib/formatos";
import { useEnvio } from "@/lib/useEnvio";
import { ErroAoCarregar } from "@/components/Erro";
import { Botao, Campo, Carregando, Cartao, Etiqueta, Vazio } from "@/components/ui";

export function MeusGrupos() {
  const { data: grupos, error, mutate } = useApi<GrupoResumo[]>("groups");
  const { data: eu } = useApi<Usuario>("me");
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
      <div className="surgir flex items-end justify-between gap-3">
        <div>
          <p className="text-sm text-suave">{eu ? `Olá, ${eu.nome.split(" ")[0]}!` : "Olá!"}</p>
          <h1 className="text-3xl font-extrabold">Meus grupos</h1>
        </div>
        {!criando && (
          <Botao onClick={() => setCriando(true)}>
            <span aria-hidden className="text-lg leading-none">+</span> Novo grupo
          </Botao>
        )}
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
          {grupos.map((g, i) => (
            <li key={g.id} className="surgir" style={{ "--i": i + 1 } as React.CSSProperties}>
              <Link
                href={`/grupos/${g.id}`}
                className="group flex items-center gap-4 rounded-2xl border border-borda bg-superficie p-4 shadow-[0_1px_0_var(--borda)] transition-all duration-300 ease-[var(--ease-mola)] hover:-translate-y-1 hover:border-marca-300 hover:shadow-[0_14px_30px_-14px_rgb(var(--sombra)/0.35)]"
              >
                <span aria-hidden className={`bola size-12 shrink-0 text-lg transition-transform duration-500 group-hover:rotate-[20deg] ${["bola-verde", "bola-ouro", ""][i % 3]}`}>
                  {g.nome.trim().charAt(0).toUpperCase()}
                </span>
                <div className="min-w-0 flex-1">
                  <p className="truncate font-display text-lg font-bold">{g.nome}</p>
                  <p className="text-sm text-suave">{plural(g.membros, "membro", "membros")}</p>
                </div>
                <div className="flex items-center gap-2">
                  <Etiqueta tom={g.meuPapel === "Membro" ? "neutro" : "verde"}>{g.meuPapel}</Etiqueta>
                  <span aria-hidden className="text-suave transition-transform duration-300 group-hover:translate-x-1 group-hover:text-marca-600">
                    →
                  </span>
                </div>
              </Link>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
