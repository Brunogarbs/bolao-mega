"use client";

import { useRouter } from "next/navigation";
import { useState } from "react";
import { api } from "@/lib/api";
import { chavesDeEnvio } from "@/lib/chaveDeEnvio";
import { Voltar } from "@/components/Cabecalho";
import { FormularioDeBolao } from "../FormularioDeBolao";

export function NovoBolao() {
  const router = useRouter();
  const [chaveDe] = useState(chavesDeEnvio);
  return (
    <div className="flex flex-col gap-4">
      <div>
        <Voltar href="/">Meus bolões</Voltar>
        <h1 className="text-3xl font-extrabold">Novo bolão</h1>
      </div>
      <FormularioDeBolao
        acao="Criar bolão"
        salvar={async (dados) => {
          const criado = await api<{ id: string }>("pools", "POST", { ...dados, chaveDeEnvio: chaveDe(JSON.stringify(dados)) });
          router.replace(`/boloes/${criado.id}`);
        }}
      />
    </div>
  );
}
