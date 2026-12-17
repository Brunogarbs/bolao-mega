/** O vídeo de 1 minuto que explica o app. O arquivo fica em public/videos, servido pelo próprio site. */
export const ENDERECO_DO_VIDEO = "/videos/como-funciona.mp4";
const CAPA = "/videos/como-funciona.jpg";

export function VideoComoFunciona({ tocarSozinho = false, aoTerminar, className = "" }: { tocarSozinho?: boolean; aoTerminar?: () => void; className?: string }) {
  return (
    <video
      src={ENDERECO_DO_VIDEO}
      poster={CAPA}
      controls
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
