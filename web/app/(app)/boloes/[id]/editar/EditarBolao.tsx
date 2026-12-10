"use client";

import { useParams, useRouter } from "next/navigation";
import { useSWRConfig } from "swr";
import { api, useApi } from "@/lib/api";
import { erroQueImpede } from "@/lib/erros";
import { podeOrganizar, type Bolao } from "@/lib/tipos";
import { ErroAoCarregar, SemAtualizar } from "@/components/Erro";
import { Aviso, Carregando, LinkBotao } from "@/components/ui";
import { FormularioDeBolao } from "../../FormularioDeBolao";

export function EditarBolao() {
  const { id } = useParams<{ id: string }>();
  const router = useRouter();
  const { mutate } = useSWRConfig();
  const { data: bolao, error, mutate: recarregar } = useApi<Bolao>(`pools/${id}`);

  const erro = erroQueImpede(error, bolao);
  if (erro) return <ErroAoCarregar erro={erro} tentarDeNovo={() => recarregar()} />;
  if (!bolao) return <Carregando />;
  if (!podeOrganizar(bolao.meuPapel)) return <Aviso tom="info">Só quem organiza o bolão pode editar os dados.</Aviso>;

  // Os dados mudaram no servidor (salvos aqui ou por outro organizador): recomeça do que vale agora.
  const versao = [bolao.nome, bolao.loteria, bolao.concurso, bolao.dezenasPorJogo, bolao.valorPorPessoa, bolao.prazoParaJogos, bolao.prazoParaPagamento, bolao.apareceNaBusca].join("|");

  return (
    <>
      <SemAtualizar erro={error} tentarDeNovo={() => recarregar()} />
      <FormularioDeBolao
        key={versao}
        titulo="Editar bolão"
        acao="Salvar alterações"
        bolao={bolao}
        salvar={async (dados) => {
          await api(`pools/${id}`, "PUT", dados);
          // A conferência é descartada: pode ser a do concurso antigo.
          await Promise.all([
            recarregar(),
            mutate(`pools/${id}/check`, undefined, { revalidate: true }),
            // O código Pix leva o valor por pessoa.
            mutate(`pools/${id}/pix`, undefined, { revalidate: true }),
            mutate("pools"),
            mutate("me/games"),
          ]);
          router.replace(`/boloes/${id}`);
        }}
        cancelar={
          <LinkBotao href={`/boloes/${id}`} variante="secundario">
            Cancelar
          </LinkBotao>
        }
      />
    </>
  );
}
