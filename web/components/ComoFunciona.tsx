"use client";

import { useLayoutEffect, useRef } from "react";

/** O vídeo de 1 minuto que explica o app. O arquivo fica em public/videos, servido pelo próprio site. */
export const ENDERECO_DO_VIDEO = "/videos/como-funciona.mp4";
const CAPA = "/videos/como-funciona.jpg";

/**
 * Só toca com a tela à vista. O Next não desmonta a página que a pessoa deixou (esconde com Activity), então sem a
 * limpeza o vídeo seguiria tocando escondido; o mesmo ao trocar de app ou de aba. Sem janela flutuante, pelo mesmo motivo.
 */
export function VideoComoFunciona({ tocarSozinho = false, aoTerminar, className = "" }: { tocarSozinho?: boolean; aoTerminar?: () => void; className?: string }) {
  const video = useRef<HTMLVideoElement>(null);

  useLayoutEffect(() => {
    const elemento = video.current;
    const pausarSeSaiu = () => {
      if (document.visibilityState === "hidden") elemento?.pause();
    };
    document.addEventListener("visibilitychange", pausarSeSaiu);
    return () => {
      document.removeEventListener("visibilitychange", pausarSeSaiu);
      elemento?.pause();
    };
  }, []);

  return (
    <video
      ref={video}
      src={ENDERECO_DO_VIDEO}
      poster={CAPA}
      controls
      controlsList="nodownload"
      disablePictureInPicture
      playsInline
      autoPlay={tocarSozinho}
      preload={tocarSozinho ? "auto" : "none"}
      onEnded={aoTerminar}
      aria-label="Vídeo: como funciona o Bolão Mega, em 1 minuto"
      // 9:16, sem passar da altura da tela; o fundo escuro aparece só enquanto carrega.
      className={`mx-auto aspect-[9/16] max-h-[75svh] w-full max-w-sm rounded-2xl bg-black shadow-lg ${className}`}
    />
  );
}
