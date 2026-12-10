"use client";

import Link from "next/link";
import { useRouter, useSearchParams } from "next/navigation";
import { useEffect, useRef, useState } from "react";
import { api } from "@/lib/api";
import { codigoDoConvite } from "@/lib/convite";
import { mensagemDe } from "@/lib/erros";
import { Aviso, Carregando } from "@/components/ui";

export function ConfirmacaoDeEmail() {
  const router = useRouter();
  const parametros = useSearchParams();
  const usuarioId = parametros.get("usuarioId");
  const token = parametros.get("token");
  const convite = codigoDoConvite(`/convite/${parametros.get("convite") ?? ""}`);
  const [erro, setErro] = useState<string | null>(usuarioId && token ? null : "Link de confirmação incompleto.");
  const enviado = useRef(false);

  useEffect(() => {
    if (!usuarioId || !token || enviado.current) return;
    enviado.current = true;
    api("auth/confirm-email", "POST", { usuarioId, token })
      .then(() => router.replace(`/entrar?confirmado=1${convite ? `&voltar=${encodeURIComponent(`/convite/${convite}`)}` : ""}`))
      .catch((e) => setErro(mensagemDe(e)));
  }, [usuarioId, token, convite, router]);

  if (!erro) return <Carregando texto="Confirmando seu e-mail…" />;
  return (
    <div className="flex flex-col gap-4">
      <h1 className="text-lg font-semibold">Confirmar e-mail</h1>
      <Aviso tom="erro">{erro}</Aviso>
      <p className="text-sm text-suave">Entre com seu usuário e senha para pedir um novo link de confirmação.</p>
      <Link href="/entrar" className="inline-flex min-h-11 items-center text-sm font-semibold text-marca-700 dark:text-marca-200">
        Ir para o login
      </Link>
    </div>
  );
}
