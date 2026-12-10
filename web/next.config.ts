import type { NextConfig } from "next";
import { politicaDeConteudo } from "./lib/csp";

const nextConfig: NextConfig = {
  async headers() {
    return [
      {
        source: "/((?!api/).*)",
        headers: [{ key: "Content-Security-Policy", value: politicaDeConteudo(process.env.NODE_ENV !== "production") }],
      },
      {
        // Só dados e bilhetes: a regra completa poderia impedir o leitor de PDF do navegador.
        source: "/api/:caminho*",
        headers: [{ key: "Content-Security-Policy", value: "frame-ancestors 'none'" }],
      },
      {
        source: "/:caminho*",
        headers: [
          { key: "X-Content-Type-Options", value: "nosniff" },
          { key: "Referrer-Policy", value: "strict-origin-when-cross-origin" },
        ],
      },
    ];
  },
  cacheComponents: true,
  partialPrefetching: true,
  turbopack: {
    rules: {
      "*.css": {
        loaders: ["@tailwindcss/turbopack"],
        as: "*.css",
      },
    },
  },
};

export default nextConfig;
