import { linkDosJogos, type Situacao } from "@/lib/whatsapp";
import type { Bolao, Jogo } from "@/lib/tipos";
import { LinkBotao } from "./ui";

const ROTULOS: Record<Situacao, string> = { faltantes: "Enviar faltantes no WhatsApp", apostados: "Enviar apostados no WhatsApp" };

/** Manda pelo WhatsApp os jogos que ainda falta apostar ou os que já foram apostados. */
export function CompartilharJogos({ bolao, situacao, jogos, className }: { bolao: Bolao; situacao: Situacao; jogos: Jogo[]; className?: string }) {
  if (jogos.length === 0) return null;
  return (
    <LinkBotao variante="secundario" href={linkDosJogos(bolao, situacao, jogos)} prefetch={false} target="_blank" rel="noopener noreferrer" className={className}>
      {ROTULOS[situacao]}
    </LinkBotao>
  );
}
