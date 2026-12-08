import { ImageResponse } from "next/og";

/** Ícone do app: bola verde com "BM". `margem` deixa a área segura dos ícones maskable. */
export function desenharIcone(tamanho: number, { margem = 0, arredondar = true } = {}) {
  const bola = tamanho - margem * 2;
  return new ImageResponse(
    (
      <div style={{ width: "100%", height: "100%", display: "flex", alignItems: "center", justifyContent: "center", background: margem ? "#0d8a47" : "transparent" }}>
        <div
          style={{
            width: bola,
            height: bola,
            borderRadius: arredondar ? "50%" : 0,
            background: "#0d8a47",
            color: "white",
            display: "flex",
            alignItems: "center",
            justifyContent: "center",
            fontSize: bola * 0.42,
            fontWeight: 700,
            letterSpacing: -bola * 0.02,
          }}
        >
          BM
        </div>
      </div>
    ),
    { width: tamanho, height: tamanho },
  );
}
