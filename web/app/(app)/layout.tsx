import { Suspense } from "react";
import { Cabecalho } from "@/components/Cabecalho";
import { Carregando } from "@/components/ui";

export default function LayoutDoApp({ children }: LayoutProps<"/">) {
  return (
    <>
      <Cabecalho />
      <main className="mx-auto w-full max-w-2xl flex-1 px-4 pt-4 pb-[calc(2rem+env(safe-area-inset-bottom))]">
        <Suspense fallback={<Carregando />}>{children}</Suspense>
      </main>
    </>
  );
}
