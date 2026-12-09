"use client";

import { api } from "@/lib/api";
import { formatarDataHora } from "@/lib/formatos";
import { podeOrganizar, type Bolao, type Membro, type Papel, type Participante } from "@/lib/tipos";
import { useApiUsuario } from "@/lib/useUsuario";
import { useEnvio } from "@/lib/useEnvio";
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
  const pagamento = useEnvio();
  const papel = useEnvio();
  const novoPapel: Papel = membro.papel === "Admin" ? "Membro" : "Admin";
  const erro = pagamento.erro ?? papel.erro;

  async function alternarPagamento(participante: Participante) {
    await pagamento.enviar(() => api(`pools/${bolao.id}/shares/${participante.participacaoId}`, "PATCH", { pago: !participante.pagou }));
    aoMudar();
  }

  async function mudarPapel() {
    await papel.enviar(() => api(`pools/${bolao.id}/members/${membro.usuarioId}`, "PATCH", { papel: novoPapel }));
    aoMudar();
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
            <div className="flex gap-4">
              {souDono && membro.papel !== "Dono" && (
                <button
                  type="button"
                  disabled={papel.carregando}
                  onClick={mudarPapel}
                  className="link-animado py-1 text-xs font-semibold text-marca-700 disabled:opacity-50 dark:text-marca-300"
                >
                  {novoPapel === "Admin" ? "Tornar admin" : "Tirar admin"}
                </button>
              )}
              {podeRemover && <SaidaDoBolao bolao={bolao} membro={membro} souEu={false} aoMudar={aoMudar} />}
            </div>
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
      {erro && <Aviso tom="erro" className="mt-2">{erro.message}</Aviso>}
    </li>
  );
}
