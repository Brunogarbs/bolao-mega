import { CabecalhoDoBolao } from "@/components/CabecalhoDoBolao";

export default function LayoutDoBolao({ children }: LayoutProps<"/boloes/[id]">) {
  return (
    <>
      <CabecalhoDoBolao />
      {children}
    </>
  );
}
