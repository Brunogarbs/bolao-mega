import type { Metadata } from "next";
import Link from "next/link";
import { VideoComoFunciona } from "@/components/ComoFunciona";
import { Marca } from "@/components/Marca";
import { Aviso } from "@/components/ui";

export const metadata: Metadata = { title: "Como funciona" };

const PASSOS: [string, string][] = [
  ["Crie o bolão", "Escolha o concurso, o valor por pessoa e os prazos para pagar e para cadastrar os jogos."],
  ["Convide pelo link", "Mande o link no grupo. Quem recebe cria a conta, confirma o e-mail e já entra no bolão."],
  ["Cadastre seus jogos", "Cada pessoa anota os próprios números, para conferir depois. Quem organiza também pode importar uma planilha."],
  ["Pague por Pix", "O Pix vai direto para a conta de quem organiza. O app não recebe nem guarda dinheiro."],
  ["Veja quem pagou", "Quem organiza confere o Pix e marca cada pagamento. Todo mundo vê quem já pagou e quem falta."],
  ["Foto do bilhete", "Quem organiza registra a aposta na lotérica, anexa a foto ou o PDF do bilhete e confirma os jogos que o app leu nele, para marcar como apostados. Todos do bolão podem abrir."],
  ["Confira o resultado", "Depois do sorteio, o app busca o resultado e mostra os acertos de cada jogo."],
  ["Divida o prêmio", "Quem organiza informa o valor recebido, e o app divide em partes iguais entre quem pagou."],
];

/** Aberta a todos: quem recebe o convite pode ver antes de criar a conta. */
export default function PaginaComoFunciona() {
  return (
    <main className="mx-auto w-full max-w-2xl flex-1 px-4 py-8">
      <Marca />
      <h1 className="mt-6 text-2xl font-extrabold">Como funciona</h1>
      <p className="text-suave">O Bolão Mega organiza o bolão da Mega-Sena entre amigos, do começo ao fim. Veja em 1 minuto:</p>

      <div className="mt-5">
        <VideoComoFunciona />
      </div>

      <Aviso tom="alerta" className="mt-6">
        <strong>O app não faz a aposta.</strong> O jogo é registrado na lotérica, por quem organiza o bolão. Aqui vocês organizam, pagam, conferem o resultado e
        dividem o prêmio.
      </Aviso>

      <section className="mt-6">
        <h2 className="text-lg font-bold">Passo a passo</h2>
        <ol className="mt-3 flex flex-col gap-3">
          {PASSOS.map(([titulo, texto], i) => (
            <li key={titulo} className="flex gap-3">
              <span aria-hidden className="bola bola-verde size-8 shrink-0 text-sm">
                {i + 1}
              </span>
              <div>
                <p className="font-bold">{titulo}</p>
                <p className="text-sm leading-relaxed text-suave">{texto}</p>
              </div>
            </li>
          ))}
        </ol>
      </section>

      <div className="mt-8 flex flex-wrap gap-x-5 text-sm font-semibold">
        <Link href="/" className="inline-flex min-h-11 items-center text-marca-700 dark:text-marca-300">
          Ir para meus bolões
        </Link>
        <Link href="/privacidade" className="inline-flex min-h-11 items-center text-marca-700 dark:text-marca-300">
          Privacidade
        </Link>
      </div>
    </main>
  );
}
