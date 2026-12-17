"use client";

import Link from "next/link";
import { useLayoutEffect, useRef, useState, useSyncExternalStore } from "react";
import { VideoComoFunciona } from "@/components/ComoFunciona";
import { Dialogo } from "@/components/Dialogo";
import { Botao, Cartao } from "@/components/ui";

// Guardado no aparelho, como o tema: em outro aparelho o convite aparece de novo, o que não atrapalha.
const CHAVE = "bolao-viu-como-funciona";
const EVENTO = "bolao-viu-como-funciona";

function assinar(avisar: () => void) {
  window.addEventListener(EVENTO, avisar);
  window.addEventListener("storage", avisar);
  return () => {
    window.removeEventListener(EVENTO, avisar);
    window.removeEventListener("storage", avisar);
  };
}

function jaViu() {
  try {
    return localStorage.getItem(CHAVE) === "1";
  } catch {
    return true; // sem armazenamento, melhor não insistir a cada visita
  }
}

function marcarComoVisto() {
  try {
    localStorage.setItem(CHAVE, "1");
  } catch {}
  window.dispatchEvent(new Event(EVENTO));
}

/** No primeiro acesso, convida a ver o vídeo de 1 minuto. Depois some; o vídeo continua em Como funciona. */
export function BoasVindas() {
  // No servidor conta como visto, para a página não piscar o cartão antes de ler o aparelho.
  const visto = useSyncExternalStore(assinar, jaViu, () => true);
  const janela = useRef<HTMLDialogElement>(null);
  const [aberto, setAberto] = useState(false);
  // Saindo do início (ex.: pelo link de Como funciona), a página fica escondida mas montada: fecha a janela.
  useLayoutEffect(() => {
    const dialogo = janela.current;
    return () => {
      dialogo?.close();
      setAberto(false);
    };
  }, []);
  // Abrir o vídeo já conta como visto; o cartão fica até a janela fechar.
  if (visto && !aberto) return null;
  const assistir = () => {
    setAberto(true);
    marcarComoVisto();
    janela.current?.showModal();
  };
  const fechar = () => {
    janela.current?.close();
    setAberto(false);
  };

  return (
    <Cartao className="flex items-center gap-4">
      <button type="button" onClick={assistir} aria-label="Assistir ao vídeo" className="group relative w-20 shrink-0 overflow-hidden rounded-xl shadow-md">
        {/* eslint-disable-next-line @next/next/no-img-element -- capa estática pequena, já no tamanho certo */}
        <img
          src="/videos/como-funciona.jpg"
          alt=""
          width={720}
          height={1280}
          className="aspect-[9/16] w-full object-cover transition-transform group-hover:scale-105"
        />
        <span aria-hidden className="absolute inset-0 m-auto flex size-9 items-center justify-center rounded-full bg-black/60 pl-0.5 text-white">
          ▶
        </span>
      </button>
      <div className="min-w-0 flex-1">
        <h2 className="font-bold">Primeira vez por aqui?</h2>
        <p className="text-sm text-suave">
          Veja em 1 minuto como o Bolão Mega funciona. Lembrete: a aposta é feita na lotérica; aqui vocês organizam e conferem.
        </p>
        <div className="mt-2 flex flex-wrap gap-2">
          <Botao onClick={assistir}>Assistir</Botao>
          <Botao variante="fantasma" onClick={marcarComoVisto}>
            Agora não
          </Botao>
        </div>
      </div>

      <Dialogo
        ref={janela}
        idDoTitulo="titulo-como-funciona"
        travado={false}
        aoFechar={() => setAberto(false)}
        className="w-[min(26rem,calc(100vw-1rem))] p-3"
      >
        <div className="mb-2 flex items-center justify-between gap-2">
          <h2 id="titulo-como-funciona" className="pl-1 font-bold">
            Como funciona
          </h2>
          <button
            type="button"
            onClick={fechar}
            aria-label="Fechar"
            className="flex size-11 items-center justify-center rounded-full text-xl text-suave hover:bg-superficie-2 hover:text-texto"
          >
            ×
          </button>
        </div>
        {/* Só existe com a janela aberta: fechada, o vídeo não toca escondido. */}
        {aberto && <VideoComoFunciona tocarSozinho />}
        <p className="mt-2 px-1 text-xs text-suave">
          O vídeo fica também em{" "}
          <Link href="/ajuda" className="font-semibold text-marca-700 underline dark:text-marca-300">
            Como funciona
          </Link>
          , no menu da sua conta.
        </p>
      </Dialogo>
    </Cartao>
  );
}
