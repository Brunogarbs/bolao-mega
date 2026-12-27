import { linkDosFaltantes } from "@/lib/whatsapp";
import type { Bolao, Jogo } from "@/lib/tipos";
import { LinkBotao } from "./ui";

/** Manda pelo WhatsApp os jogos que ainda falta apostar. */
export function CompartilharFaltantes({ bolao, faltam, className }: { bolao: Bolao; faltam: Jogo[]; className?: string }) {
  if (faltam.length === 0) return null;
  return (
    <LinkBotao variante="secundario" href={linkDosFaltantes(bolao, faltam)} prefetch={false} target="_blank" rel="noopener noreferrer" className={className}>
      Enviar faltantes no WhatsApp
    </LinkBotao>
  );
}
