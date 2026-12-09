/** O site não aceita mais de 4,5 MB por envio; a Api recusa acima disto. */
export const MAIOR_ARQUIVO = 4 * 1024 * 1024;
const MAIOR_LADO = 2000;

/** Reduz mantendo a proporção; nunca aumenta. */
export function caberEm(largura: number, altura: number, maiorLado = MAIOR_LADO) {
  const escala = Math.min(1, maiorLado / Math.max(largura, altura));
  return { largura: Math.max(1, Math.round(largura * escala)), altura: Math.max(1, Math.round(altura * escala)) };
}

/**
 * Prepara o bilhete para enviar. A foto é sempre refeita: fica leve e perde os dados da câmera, como o lugar onde
 * foi tirada. O PDF vai como está.
 */
export async function prepararBilhete(arquivo: File): Promise<File> {
  const ehPdf = arquivo.type === "application/pdf" || /\.pdf$/i.test(arquivo.name);
  const pronto = ehPdf ? arquivo : await refazerFoto(arquivo);
  if (pronto.size > MAIOR_ARQUIVO) throw new Error("O arquivo é muito grande. Envie um PDF de até 4 MB ou tire uma foto.");
  return pronto;
}

async function refazerFoto(arquivo: File): Promise<File> {
  // Respeita a rotação da câmera. Falha em formato que o navegador não lê (HEIC fora do iPhone, por exemplo).
  const imagem = await createImageBitmap(arquivo, { imageOrientation: "from-image" }).catch(() => null);
  if (!imagem) throw new Error("Não foi possível ler esta foto. Envie em JPEG ou PNG, ou um PDF.");
  try {
    const { largura, altura } = caberEm(imagem.width, imagem.height);
    const tela = document.createElement("canvas");
    tela.width = largura;
    tela.height = altura;
    const pincel = tela.getContext("2d");
    if (!pincel) throw new Error("Seu navegador não conseguiu preparar a foto.");
    // JPEG não tem transparência: sem o fundo, um PNG transparente ficaria preto.
    pincel.fillStyle = "#fff";
    pincel.fillRect(0, 0, largura, altura);
    pincel.drawImage(imagem, 0, 0, largura, altura);
    const jpeg = await new Promise<Blob | null>((pronto) => tela.toBlob(pronto, "image/jpeg", 0.82));
    if (!jpeg) throw new Error("Seu navegador não conseguiu preparar a foto.");
    return new File([jpeg], `${arquivo.name.replace(/\.[^.]+$/, "") || "bilhete"}.jpg`, { type: "image/jpeg" });
  } finally {
    imagem.close();
  }
}
