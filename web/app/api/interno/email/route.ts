import { createHash, timingSafeEqual } from "node:crypto";
import nodemailer from "nodemailer";
import { lerMensagemDeEmail } from "@/lib/mensagemDeEmail";
import { respostaDeErro } from "@/lib/servidor";

const TEMPO_LIMITE = 15_000;

/**
 * Envia por SMTP o e-mail que a Api pediu, porque a hospedagem gratuita dela bloqueia SMTP. Só a Api chama, com o
 * segredo. 4xx: não adianta tentar de novo; 5xx: a Api tenta outra vez. Nunca registre o corpo: tem o link com token.
 */
export async function POST(request: Request) {
  const segredo = process.env.SEGREDO_DO_FRONT ?? "";
  if (segredo.length < 32 || !iguais(request.headers.get("x-segredo-do-front") ?? "", segredo))
    return respostaDeErro(401, "nao_autorizado", "Não autorizado.");

  const mensagem = lerMensagemDeEmail(await request.json().catch(() => null));
  if (!mensagem) return respostaDeErro(400, "mensagem_invalida", "Mensagem inválida.");

  const usuario = process.env.EMAIL_USUARIO;
  const senha = process.env.EMAIL_SENHA;
  const remetente = process.env.EMAIL_REMETENTE || usuario;
  if (!remetente || Boolean(usuario) !== Boolean(senha)) {
    console.error("EMAIL_USUARIO e EMAIL_SENHA não configurados.");
    return respostaDeErro(422, "email_nao_configurado", "Envio de e-mail não configurado.");
  }

  const servidor = process.env.EMAIL_SERVIDOR || "smtp.gmail.com";
  const porta = Number(process.env.EMAIL_PORTA || 465);
  const correio = nodemailer.createTransport({
    host: servidor,
    port: porta,
    secure: porta === 465,
    // Só a caixa de entrada local de teste pode ficar sem criptografia.
    requireTLS: porta !== 465 && servidor !== "localhost",
    auth: usuario && senha ? { user: usuario, pass: senha } : undefined,
    connectionTimeout: TEMPO_LIMITE,
    greetingTimeout: TEMPO_LIMITE,
    socketTimeout: TEMPO_LIMITE,
    disableFileAccess: true,
    disableUrlAccess: true,
  });

  try {
    await correio.sendMail({
      from: { name: "Bolão Mega", address: remetente },
      to: mensagem.para,
      subject: mensagem.assunto,
      text: mensagem.corpo,
      html: mensagem.html,
    });
    return new Response(null, { status: 204 });
  } catch (erro) {
    const { code, responseCode } = erro as { code?: string; responseCode?: number };
    console.error(`E-mail não enviado: ${code ?? "erro"} ${responseCode ?? ""}`);
    return code === "EAUTH" || (responseCode ?? 0) >= 500
      ? respostaDeErro(422, "email_recusado", "O servidor de e-mail recusou.")
      : respostaDeErro(502, "email_indisponivel", "O servidor de e-mail não respondeu.");
  }
}

/** Compara sem revelar, pelo tempo, quantos caracteres acertaram. */
function iguais(a: string, b: string): boolean {
  const resumo = (texto: string) => createHash("sha256").update(texto).digest();
  return timingSafeEqual(resumo(a), resumo(b));
}
