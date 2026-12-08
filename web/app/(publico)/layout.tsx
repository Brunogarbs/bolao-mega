import Link from "next/link";
import { Suspense } from "react";
import { Carregando } from "@/components/ui";

export default function LayoutPublico({ children }: LayoutProps<"/">) {
  return (
    <main className="mx-auto flex w-full max-w-sm flex-1 flex-col justify-center px-4 py-10">
      <Link href="/entrar" className="mb-8 flex flex-col items-center gap-2 text-center">
        <span aria-hidden className="inline-flex size-14 items-center justify-center rounded-full bg-marca-600 text-lg font-bold text-white shadow">
          BM
        </span>
        <span className="text-2xl font-bold text-marca-700 dark:text-marca-200">Bolão Mega</span>
        <span className="text-sm text-suave">Bolões da Mega-Sena entre amigos</span>
      </Link>
      <div className="rounded-2xl border border-borda bg-superficie p-5 shadow-sm">
        <Suspense fallback={<Carregando />}>{children}</Suspense>
      </div>
    </main>
  );
}
