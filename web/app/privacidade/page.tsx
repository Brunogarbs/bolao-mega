import type { Metadata } from "next";
import { Marca } from "@/components/Marca";

export const metadata: Metadata = { title: "Privacidade" };

/** Aberta a todos. Ao mudar o que o app guarda ou por onde os dados passam, atualize o texto e a data. */
const ATUALIZADA_EM = "27 de dezembro de 2026";

export default function PaginaPrivacidade() {
  // Lido no build: trocar a variável exige publicar de novo.
  const contato = process.env.CONTATO_PRIVACIDADE;
  return (
    <main className="mx-auto w-full max-w-2xl flex-1 px-4 py-8">
      <Marca />
      <h1 className="mt-6 text-2xl font-extrabold">Privacidade</h1>
      <p className="text-sm text-suave">Atualizada em {ATUALIZADA_EM}</p>

      <Secao titulo="O que guardamos">
        <ul className="list-disc space-y-1 pl-5">
          <li>Da sua conta: nome, nome de usuário, e-mail e senha. A senha fica embaralhada (hash); ninguém consegue lê-la.</li>
          <li>Dos convites: quem convidou quem. O e-mail de quem ainda não tem conta serve só para enviar o convite e não vai para o banco de dados.</li>
          <li>Dos pedidos para entrar em um bolão: quem pediu, quando e qual foi a resposta.</li>
          <li>Dos bolões: quem participa, os jogos, se cada pessoa pagou e quando, e a divisão do prêmio.</li>
          <li>
            De quem participa sem conta: só o nome que o organizador digitou, para identificar os jogos e o pagamento. Se a pessoa criar a conta pelo link que recebeu,
            o nome passa a ser o da conta. Sai junto com o bolão ou quando o organizador a remove.
          </li>
        </ul>
        <p>
          Se quem criou o bolão informar, guardamos também a chave Pix e o nome de quem recebe. Guardamos ainda as fotos e os PDFs dos bilhetes que os organizadores anexam;
          as fotos são refeitas no seu aparelho antes do envio e chegam sem a localização da câmera.
          Os números dos jogos são lidos do bilhete no próprio aparelho, sem passar por outro serviço. Tudo isso é apagado junto com o bolão.
        </p>
        <p>O app não guarda dinheiro nem dados de cartão ou conta bancária. As planilhas que você importa são lidas e descartadas.</p>
      </Secao>

      <Secao titulo="Para que usamos">
        <p>Só para o app funcionar: entrar na conta, organizar o bolão, confirmar seu e-mail e trocar a senha. Não há anúncios, e não vendemos dados.</p>
      </Secao>

      <Secao titulo="Quem vê">
        <p>
          Quem você convida vê seu nome. As pessoas do mesmo bolão veem seu nome, seu usuário, seus jogos e se você já pagou, e também a chave Pix e os bilhetes do bolão. Seu e-mail não aparece para elas. Quem administra o site
          tem acesso técnico ao banco de dados.
        </p>
        <p>
          Quem cria um bolão pode deixá-lo aparecer na busca: aí qualquer pessoa com conta vê o nome do bolão, o valor, os prazos, quantas pessoas há e o nome de quem criou.
          Quem tem o código do bolão vê o mesmo, ainda que ele não apareça na busca. Os jogos e as outras pessoas só aparecem para quem está no bolão. Se você pede para
          entrar, os organizadores veem seu nome e seu usuário, e quem criou o bolão recebe um e-mail com seu primeiro nome.
        </p>
      </Secao>

      <Secao titulo="Por onde os dados passam">
        <p>
          O site fica na Vercel, em São Paulo; o servidor, no Render, e o banco de dados, no Neon, ficam nos Estados Unidos. Os e-mails passam pela Vercel e saem pelo
          Gmail. Os resultados vêm da Caixa ou da Loterias API, e só o número do concurso é enviado para elas.
          Se você enviar os jogos que faltam pelo WhatsApp, os números e os nomes vão na mensagem, para quem você escolher.
        </p>
      </Secao>

      <Secao titulo="Cookies">
        <p>Um só, para manter você conectado. Não há cookies de rastreamento. A escolha de tema claro ou escuro fica no seu aparelho.</p>
      </Secao>

      <Secao titulo="Seus direitos">
        <p>
          Você pode ver seus dados e excluir a conta a qualquer momento em “Minha conta”. Seu nome, usuário e e-mail são apagados na hora; seus jogos em
          bolões de outras pessoas, e os bilhetes que você anexou neles, continuam lá sem o seu nome. Cópias de segurança são apagadas depois, no ciclo normal do provedor.
        </p>
        <p>
          Para corrigir um dado ou tirar dúvidas, {contato ? <>escreva para <a href={`mailto:${contato}`} className="font-semibold text-marca-700 underline dark:text-marca-300">{contato}</a>.</> : "fale com quem convidou você para o bolão."}
        </p>
      </Secao>
    </main>
  );
}

function Secao({ titulo, children }: { titulo: string; children: React.ReactNode }) {
  return (
    <section className="mt-6 flex flex-col gap-2 leading-relaxed">
      <h2 className="text-lg font-bold">{titulo}</h2>
      {children}
    </section>
  );
}
