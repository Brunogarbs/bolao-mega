"use client";

import { api } from "@/lib/api";
import { formatarDataHora } from "@/lib/formatos";
import { podeOrganizar, type Bolao, type Membro, type Papel, type Participante } from "@/lib/tipos";
import { useApiUsuario } from "@/lib/useUsuario";
import { useEnvio } from "@/lib/useEnvio";
import { Confirmacao } from "@/components/Confirmacao";
import { Carimbo } from "@/components/efeitos";
import { Aviso, Botao, Cartao, Etiqueta, TituloDoCartao } from "@/components/ui";
import { SaidaDoBolao } from "./SaidaDoBolao";

/** Quem está no bolão: pagamento (organizadores marcam) e papel (o dono define). */
export function Pessoas({ bolao, aoMudar }: { bolao: Bolao; aoMudar: () => void }) {
  const eu = useApiUsuario();
  const participantes = new Map(bolao.participantes.map((p) => [p.usuarioId, p]));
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
      </ul>
    </Cartao>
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
