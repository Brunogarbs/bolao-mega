// Copia o leitor de bilhetes (OCR e PDF) de node_modules para public/leitor. Servido pelo próprio site, a CSP continua
// fechada para fora e nenhum bilhete depende de serviço de terceiro. Roda antes do dev e do build (predev/prebuild).
import { copyFile, mkdir, rm } from "node:fs/promises";
import { basename } from "node:path";
import { fileURLToPath } from "node:url";

const daRaiz = (caminho) => fileURLToPath(new URL(`../${caminho}`, import.meta.url));
const destino = daRaiz("public/leitor");

const arquivos = [
  "tesseract.js/dist/worker.min.js",
  // O leitor escolhe uma das três conforme o aparelho.
  "tesseract.js-core/tesseract-core-lstm.wasm.js",
  "tesseract.js-core/tesseract-core-simd-lstm.wasm.js",
  "tesseract.js-core/tesseract-core-relaxedsimd-lstm.wasm.js",
  "@tesseract.js-data/eng/4.0.0_best_int/eng.traineddata.gz",
  "pdfjs-dist/legacy/build/pdf.worker.min.mjs",
];

await rm(destino, { recursive: true, force: true });
await mkdir(destino, { recursive: true });
await Promise.all(arquivos.map((a) => copyFile(daRaiz(`node_modules/${a}`), `${destino}/${basename(a)}`)));
