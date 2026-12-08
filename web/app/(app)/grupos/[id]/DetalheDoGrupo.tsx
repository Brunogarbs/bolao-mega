"use client";

import Link from "next/link";
import { useParams } from "next/navigation";
import { useState } from "react";
import { api, useApi } from "@/lib/api";
import { formatarDataHora, formatarMoeda, NOMES_DAS_LOTERIAS } from "@/lib/formatos";
import { podeOrganizar, type Convite, type Grupo, type Membro, type Papel } from "@/lib/tipos";
import { useEnvio } from "@/lib/useEnvio";
import { Voltar } from "@/components/Cabecalho";
import { ErroAoCarregar } from "@/components/Erro";
import { Aviso, Botao, Carregando, Cartao, Etiqueta, LinkBotao, TituloDoCartao, Vazio } from "@/components/ui";

export function DetalheDoGrupo() {
  const { id } = useParams<{ id: string }>();
  const { data: grupo, error, mutate } = useApi<Grupo>(`groups/${id}`);
  const [agora] = useState(() => Date.now());

  if (error) return <ErroAoCarregar erro={error} tentarDeNovo={() => mutate()} />;
  if (!grupo) return <Carregando />;

  const organiza = podeOrganizar(grupo.meuPapel);
  return (
    <div className="flex flex-col gap-4">
      <div>
        <Voltar href="/">Meus grupos</Voltar>
        <div className="surgir flex items-center justify-between gap-3">
          <h1 className="text-3xl font-extrabold">{grupo.nome}</h1>
          <Etiqueta tom={organiza ? "verde" : "neutro"}>{grupo.meuPapel}</Etiqueta>
        </div>
      </div>

      <Cartao>
        <TituloDoCartao acao={organiza && <LinkBotao href={`/grupos/${id}/novo-bolao`}>Novo bolão</LinkBotao>}>Bolões</TituloDoCartao>
        {grupo.boloes.length === 0 ? (
          <Vazio titulo="Nenhum bolão ainda.">{organiza ? "Crie o primeiro bolão do grupo." : "Quando alguém organizar um bolão, ele aparece aqui."}</Vazio>
        ) : (
          <ul className="flex flex-col gap-3">
            {grupo.boloes.map((b, i) => {
              const aberto = new Date(b.prazoParaJogos).getTime() > agora;
              return (
                <li key={b.id} className="surgir sombra-bilhete" style={{ "--i": i + 1 } as React.CSSProperties}>
                  <Link href={`/boloes/${b.id}`} className="bilhete group block rounded-2xl bg-superficie-2 px-5 py-4">
                    <div className="flex items-start justify-between gap-3">
                      <div className="min-w-0">
                        <p className="text-[11px] font-bold tracking-widest text-marca-700 uppercase dark:text-marca-300">
                          {NOMES_DAS_LOTERIAS[b.loteria]} · {b.concurso}
                        </p>
                        <p className="truncate font-display text-lg font-bold">{b.nome}</p>
                      </div>
                      <Etiqueta tom={aberto ? "verde" : "neutro"}>{aberto ? "Aberto" : "Encerrado"}</Etiqueta>
                    </div>
                    <div className="picote my-3" />
                    <div className="flex items-center justify-between gap-3 text-sm">
                      <span className="text-suave">
                        {aberto ? "Jogos até " : "Encerrado em "}
                        <span className="tabular text-texto">{formatarDataHora(b.prazoParaJogos)}</span>
                      </span>
                      <span className="tabular font-display font-bold">{formatarMoeda(b.valorPorPessoa)}</span>
                    </div>
                  </Link>
                </li>
              );
            })}
          </ul>
        )}
      </Cartao>

      {organiza && <Convidar grupoId={id} />}

      <Cartao>
        <TituloDoCartao>Membros ({grupo.membros.length})</TituloDoCartao>
        <ul className="flex flex-col divide-y divide-borda">
          {grupo.membros.map((m) => (
            <LinhaDoMembro key={m.usuarioId} membro={m} grupoId={id} souDono={grupo.meuPapel === "Dono"} aoMudar={() => mutate()} />
          ))}
        </ul>
      </Cartao>
    </div>
  );
}

function LinhaDoMembro({ membro, grupoId, souDono, aoMudar }: { membro: Membro; grupoId: string; souDono: boolean; aoMudar: () => void }) {
  const { carregando, erro, enviar } = useEnvio();
  const novoPapel: Papel = membro.papel === "Admin" ? "Membro" : "Admin";

  async function mudarPapel() {
    await enviar(() => api(`groups/${grupoId}/members/${membro.usuarioId}`, "PATCH", { papel: novoPapel }));
    aoMudar();
  }

  return (
    <li className="py-2.5">
      <div className="flex items-center justify-between gap-3">
        <div className="min-w-0">
          <p className="truncate font-medium">{membro.nome}</p>
          <p className="truncate text-sm text-suave">@{membro.usuario}</p>
        </div>
        <div className="flex items-center gap-2">
          {membro.papel !== "Membro" && <Etiqueta tom="verde">{membro.papel}</Etiqueta>}
          {souDono && membro.papel !== "Dono" && (
            <Botao variante="fantasma" className="min-h-9 px-2 text-xs" carregando={carregando} onClick={mudarPapel}>
              {novoPapel === "Admin" ? "Tornar admin" : "Tirar admin"}
            </Botao>
          )}
        </div>
      </div>
      {erro && <Aviso tom="erro" className="mt-2">{erro.message}</Aviso>}
    </li>
  );
}

function Convidar({ grupoId }: { grupoId: string }) {
  const [convite, setConvite] = useState<Convite | null>(null);
  const [copiado, setCopiado] = useState(false);
  const { carregando, erro, enviar } = useEnvio();

  async function gerar() {
    setCopiado(false);
    const novo = await enviar(() => api<Convite>(`groups/${grupoId}/invites`, "POST", {}));
    if (novo) setConvite(novo);
  }

  async function compartilhar() {
    if (!convite) return;
    const texto = `Entre no meu grupo do Bolão Mega: ${convite.link}`;
    if (navigator.share) {
      await navigator.share({ title: "Convite para o Bolão Mega", text: texto, url: convite.link }).catch(() => undefined);
    } else {
      await navigator.clipboard.writeText(convite.link);
      setCopiado(true);
    }
  }

  return (
    <Cartao>
      <TituloDoCartao>Convidar amigos</TituloDoCartao>
      {erro && <Aviso tom="erro" className="mb-3">{erro.message}</Aviso>}
      {convite ? (
        <div className="flex flex-col gap-3">
          <p className="break-all rounded-xl bg-fundo px-3 py-2 font-mono text-sm">{convite.link}</p>
          <p className="text-xs text-suave">Vale até {formatarDataHora(convite.expiraEm)}. Quem abrir o link entra no grupo.</p>
          <div className="flex gap-2">
            <Botao className="flex-1" onClick={compartilhar}>
              {copiado ? "Link copiado!" : "Compartilhar link"}
            </Botao>
            <Botao variante="secundario" onClick={gerar} carregando={carregando}>
              Gerar outro
            </Botao>
          </div>
        </div>
      ) : (
        <div className="flex flex-col gap-3">
          <p className="text-sm text-suave">Gere um link e mande no grupo do WhatsApp.</p>
          <Botao variante="secundario" onClick={gerar} carregando={carregando}>
            Gerar link de convite
          </Botao>
        </div>
      )}
    </Cartao>
  );
}
