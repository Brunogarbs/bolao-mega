import { Suspense } from "react";
import { CabecalhoDoBolao } from "@/components/CabecalhoDoBolao";

export default function LayoutDoBolao({ children }: LayoutProps<"/boloes/[id]">) {
  return (
    <>
      <Suspense fallback={<div className="esqueleto mb-4 h-36 rounded-2xl" />}>
        <CabecalhoDoBolao />
      </Suspense>
      {children}
    </>
  );
}
