import { desenharIcone } from "@/lib/icone";

const TAMANHOS: Record<string, { tamanho: number; maskable: boolean }> = {
  "192.png": { tamanho: 192, maskable: false },
  "512.png": { tamanho: 512, maskable: false },
  "maskable-512.png": { tamanho: 512, maskable: true },
};

export function generateStaticParams() {
  return Object.keys(TAMANHOS).map((tamanho) => ({ tamanho }));
}

export async function GET(_request: Request, ctx: RouteContext<"/icones/[tamanho]">) {
  const icone = TAMANHOS[(await ctx.params).tamanho];
  if (!icone) return new Response(null, { status: 404 });
  return desenharIcone(icone.tamanho, { margem: icone.maskable ? icone.tamanho * 0.1 : 0 });
}
