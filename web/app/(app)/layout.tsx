import { Suspense } from "react";
import { Cabecalho } from "@/components/Cabecalho";
import { Carregando } from "@/components/ui";

export default function LayoutDoApp({ children }: LayoutProps<"/">) {
  return (
    <>
      <Suspense fallback={<div className="h-[calc(3.75rem+env(safe-area-inset-top))] border-b border-borda" />}>
        <Cabecalho />
      </Suspense>
      <main className="mx-auto w-full max-w-2xl flex-1 px-4 pt-5 pb-[calc(2.5rem+env(safe-area-inset-bottom))]">
        <Suspense fallback={<Carregando />}>{children}</Suspense>
      </main>
    </>
  );
}
