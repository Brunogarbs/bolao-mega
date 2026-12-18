"use client";

import { useState } from "react";
import { api } from "@/lib/api";
import { formatarDataHora } from "@/lib/formatos";
import { podeOrganizar, type Bolao, type Convite, type Membro, type Papel, type Participante } from "@/lib/tipos";
import { useApiUsuario } from "@/lib/useUsuario";
import { useEnvio } from "@/lib/useEnvio";
import { Confirmacao } from "@/components/Confirmacao";
import { Carimbo } from "@/components/efeitos";
import { Formulario } from "@/components/Formulario";
import { Aviso, Botao, Campo, Cartao, Etiqueta, TituloDoCartao } from "@/components/ui";
import { SaidaDoBolao } from "./SaidaDoBolao";

/** Quem está no bolão: pagamento (organizadores marcam) e papel (o dono define). */
export function Pessoas({ bolao, aoMudar }: { bolao: Bolao; aoMudar: () => void }) {
  const eu = useApiUsuario();
  const participantes = new Map(bolao.participantes.map((p) => [p.usuarioId, p]));
  const semConta = bolao.participantes.filter((p) => p.usuarioId === null);
  const organiza = podeOrganizar(bolao.meuPapel);
  // Participantes primeiro; depois quem só acompanha.
  const membros = [...bolao.membros].sort((a, b) => Number(participantes.has(b.usuarioId)) - Number(participantes.has(a.usuarioId)));
  return (
    <Cartao>
      <TituloDoCartao>
        Pessoas ({bolao.pagantes}/{bolao.participantes.length} pagos)
      </TituloDoCartao>
      <ul className="divide-y divide-borda">
        {membros.map((m) => (
          <LinhaDaPessoa
            key={m.usuarioId}
            bolao={bolao}
            membro={m}
            participante={participantes.get(m.usuarioId)}
            souEu={m.usuarioId === eu?.id}
            aoMudar={aoMudar}
          />
        ))}
        {semConta.map((p) => (
          <LinhaSemConta key={p.participacaoId} bolao={bolao} participante={p} organiza={organiza} aoMudar={aoMudar} />
        ))}
      </ul>
      {organiza && new Date(bolao.prazoParaPagamento) > new Date() && <CadastrarSemConta bolaoId={bolao.id} aoCadastrar={aoMudar} />}
    </Cartao>
  );
}

/** Quem não tem conta: o organizador registra jogos e pagamento por ela até ela entrar pelo link pessoal. */
function CadastrarSemConta({ bolaoId, aoCadastrar }: { bolaoId: string; aoCadastrar: () => void }) {
  const [aberto, setAberto] = useState(false);
  const [nome, setNome] = useState("");
  const { carregando, erro, mensagem, setMensagem, enviar } = useEnvio();

  async function cadastrar(e: React.FormEvent) {
    e.preventDefault();
    const limpo = nome.trim();
    const ok = await enviar(async () => {
      await api(`pools/${bolaoId}/people`, "POST", { nome: limpo });
      return true;
    });
    if (!ok) return;
    setMensagem(`${limpo} entrou no bolão. Agora dá para marcar o pagamento e cadastrar os jogos.`);
    setNome("");
    aoCadastrar();
  }

  if (!aberto)
    return (
      <Botao variante="secundario" className="mt-3 w-full" onClick={() => setAberto(true)}>
        Adicionar pessoa sem conta
      </Botao>
    );

  return (
    <Formulario erro={erro} onSubmit={cadastrar} className="mt-3 flex flex-col gap-3 border-t border-borda pt-3">
      {erro && !erro.campo("nome") && <Aviso tom="erro">{erro.message}</Aviso>}
      {mensagem && <Aviso tom="sucesso">{mensagem}</Aviso>}
      <Campo
        id="nome"
        rotulo="Nome de quem não tem conta"
        autoComplete="off"
        maxLength={60}
        value={nome}
        onChange={(e) => setNome(e.target.value)}
        erro={erro?.campo("nome")}
        ajuda="Você registra os jogos e o pagamento dessa pessoa. Se ela criar uma conta depois, mande o link pessoal e tudo passa para ela."
      />
      <div className="flex gap-2">
        <Botao type="submit" className="flex-1" carregando={carregando} disabled={nome.trim().length === 0}>
          Adicionar
        </Botao>
        <Botao variante="secundario" onClick={() => setAberto(false)}>
          Fechar
        </Botao>
      </div>
    </Formulario>
  );
}

function LinhaSemConta({ bolao, participante: p, organiza, aoMudar }: { bolao: Bolao; participante: Participante; organiza: boolean; aoMudar: () => void }) {
  const pagamento = useEnvio();
  const remocao = useEnvio();
  const vinculo = useEnvio();
  const [convite, setConvite] = useState<Convite | null>(null);
  const [copiado, setCopiado] = useState(false);

  async function alternarPagamento() {
    await pagamento.enviar(() => api(`pools/${bolao.id}/shares/${p.participacaoId}`, "PATCH", { pago: !p.pagou }));
    aoMudar();
  }

  async function remover() {
    const ok = await remocao.enviar(async () => {
      await api(`pools/${bolao.id}/people/${p.participacaoId}`, "DELETE");
      return true;
    });
    if (ok) aoMudar();
    return ok === true;
  }

  async function gerarLink() {
    setCopiado(false);
    const novo = await vinculo.enviar(() => api<Convite>(`pools/${bolao.id}/people/${p.participacaoId}/link`, "POST"));
    if (novo) setConvite(novo);
  }

  async function compartilhar() {
    if (!convite) return;
    const texto = `${p.nome}, crie sua conta no Bolão Mega por este link: seus jogos do bolão ${bolao.nome} já estão lá.`;
    if (navigator.share) await navigator.share({ title: bolao.nome, text: texto, url: convite.link }).catch(() => undefined);
    else {
      await navigator.clipboard.writeText(convite.link);
      setCopiado(true);
    }
  }

  return (
    <li className="py-2.5">
      <div className="flex items-center justify-between gap-3">
        <div className="flex min-w-0 items-center gap-3">
          <span aria-hidden className={`bola size-9 shrink-0 text-sm transition-all duration-300 ${p.pagou ? "bola-verde" : "bola-apagada"}`}>
            {p.nome.trim().charAt(0).toUpperCase()}
          </span>
          <div className="min-w-0">
            <p className="flex items-center gap-2">
              <span className="truncate font-semibold">{p.nome}</span>
              <Etiqueta>Sem conta</Etiqueta>
            </p>
            <p className="text-xs text-suave">{p.pagoEm ? `pagou em ${formatarDataHora(p.pagoEm)}` : "pagamento pendente"}</p>
          </div>
        </div>
        <div className="flex shrink-0 flex-col items-end gap-2 sm:flex-row sm:items-center sm:gap-3">
          {p.pagou ? <Carimbo>Pago</Carimbo> : <Carimbo tom="vermelho">Caloteiro</Carimbo>}
          {organiza && (
            <Botao variante={p.pagou ? "fantasma" : "primario"} className="px-3 text-xs" carregando={pagamento.carregando} onClick={alternarPagamento}>
              {p.pagou ? "Desfazer" : "Marcar pago"}
            </Botao>
          )}
        </div>
      </div>
      {organiza && (
        <div className="ml-9 flex flex-wrap gap-3">
          <Botao variante="fantasma" className="px-3 text-xs" carregando={vinculo.carregando} onClick={gerarLink}>
            {convite ? "Gerar outro link" : "Link para criar conta"}
          </Botao>
          <Confirmacao
            rotulo="Remover"
            rotuloAcessivel={`Remover ${p.nome}`}
            className="px-3 text-xs text-red-700 dark:text-red-300"
            titulo={`Remover ${p.nome} do bolão?`}
            acao="Remover"
            perigo
            carregando={remocao.carregando}
            erro={remocao.erro}
            aoAbrir={remocao.limparErro}
            aoConfirmar={remover}
          >
            Os jogos cadastrados para essa pessoa saem junto. Não dá para desfazer.
          </Confirmacao>
        </div>
      )}
      {convite && (
        <div className="mt-2 ml-9 flex flex-col gap-2">
          <p className="surgir rounded-xl bg-fundo px-3 py-2 font-mono text-sm break-all">{convite.link}</p>
          <p className="text-xs text-suave">
            Só para {p.nome}, vale uma vez, até {formatarDataHora(convite.expiraEm)}. Ao entrar por ele, os jogos e o pagamento passam para a conta dela.
          </p>
          <Botao className="self-start px-4 text-sm" onClick={compartilhar}>
            {copiado ? "Link copiado!" : "Compartilhar link"}
          </Botao>
        </div>
      )}
      {(pagamento.erro ?? vinculo.erro) && <Aviso tom="erro" className="mt-2">{(pagamento.erro ?? vinculo.erro)!.message}</Aviso>}
    </li>
  );
}

function LinhaDaPessoa({
  bolao,
  membro,
  participante: p,
  souEu,
  aoMudar,
}: {
  bolao: Bolao;
  membro: Membro;
  participante?: Participante;
  souEu: boolean;
  aoMudar: () => void;
}) {
  const organiza = podeOrganizar(bolao.meuPapel);
  const souDono = bolao.meuPapel === "Dono";
  // Só o dono remove admin; para sair há um botão próprio no fim da página.
  const podeRemover = !souEu && (membro.papel === "Membro" ? organiza : membro.papel === "Admin" && souDono);
  const podeMudarPapel = souDono && membro.papel !== "Dono";
  const pagamento = useEnvio();
  const papel = useEnvio();
  const novoPapel: Papel = membro.papel === "Admin" ? "Membro" : "Admin";

  async function alternarPagamento(participante: Participante) {
    await pagamento.enviar(() => api(`pools/${bolao.id}/shares/${participante.participacaoId}`, "PATCH", { pago: !participante.pagou }));
    aoMudar();
  }

  async function mudarPapel() {
    const ok = await papel.enviar(async () => {
      await api(`pools/${bolao.id}/members/${membro.usuarioId}`, "PATCH", { papel: novoPapel });
      return true;
    });
    if (ok) aoMudar();
    return ok === true;
  }

  return (
    <li className="py-2.5">
      <div className="flex items-center justify-between gap-3">
        <div className="flex min-w-0 items-center gap-3">
          <span aria-hidden className={`bola size-9 shrink-0 text-sm transition-all duration-300 ${p?.pagou ? "bola-verde" : "bola-apagada"}`}>
            {membro.nome.trim().charAt(0).toUpperCase()}
          </span>
          <div className="min-w-0">
            <p className="flex items-center gap-2">
              <span className="truncate font-semibold">{membro.nome}</span>
              {membro.papel !== "Membro" && <Etiqueta>{membro.papel}</Etiqueta>}
            </p>
            <p className="text-xs text-suave">
              {!p ? "só acompanha" : p.pagoEm ? `pagou em ${formatarDataHora(p.pagoEm)}` : "pagamento pendente"}
            </p>
          </div>
        </div>
        {p && (
          <div className="flex shrink-0 flex-col items-end gap-2 sm:flex-row sm:items-center sm:gap-3">
            {p.pagou ? <Carimbo>Pago</Carimbo> : <Carimbo tom="vermelho">Caloteiro</Carimbo>}
            {organiza && (
              <Botao
                variante={p.pagou ? "fantasma" : "primario"}
                className="px-3 text-xs"
                carregando={pagamento.carregando}
                onClick={() => alternarPagamento(p)}
              >
                {p.pagou ? "Desfazer" : "Marcar pago"}
              </Botao>
            )}
          </div>
        )}
      </div>
      {(podeMudarPapel || podeRemover) && (
        // Alinhado ao nome (o texto dos botões, não a borda), em linha própria para caber o toque sem esbarrar.
        <div className="ml-9 flex gap-3">
          {podeMudarPapel && (
            <Confirmacao
              rotulo={novoPapel === "Admin" ? "Tornar admin" : "Tirar admin"}
              rotuloAcessivel={novoPapel === "Admin" ? `Tornar ${membro.nome} admin` : `Tirar ${membro.nome} de admin`}
              className="px-3 text-xs"
              titulo={novoPapel === "Admin" ? `Tornar ${membro.nome} admin?` : `Tirar ${membro.nome} de admin?`}
              acao={novoPapel === "Admin" ? "Tornar admin" : "Tirar admin"}
              carregando={papel.carregando}
              erro={papel.erro}
              aoAbrir={papel.limparErro}
              aoConfirmar={mudarPapel}
            >
              {novoPapel === "Admin"
                ? "A pessoa vai poder editar o bolão, marcar pagamentos, convidar e remover gente, mexer nos jogos de todos e informar o resultado. A chave Pix continua só com você."
                : "A pessoa continua no bolão, mas deixa de organizar."}
            </Confirmacao>
          )}
          {podeRemover && <SaidaDoBolao bolao={bolao} membro={membro} souEu={false} aoMudar={aoMudar} />}
        </div>
      )}
      {pagamento.erro && <Aviso tom="erro" className="mt-2">{pagamento.erro.message}</Aviso>}
    </li>
  );
}
