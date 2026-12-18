export interface PessoaComJogos {
  participacaoId: string;
  nome: string;
  jogos: number;
}

/**
 * Quantos jogos cada participante fez, para o filtro. Quem ainda não jogou aparece com zero;
 * você vem primeiro e o resto em ordem alfabética. Pela participação, porque quem não tem conta também joga.
 */
export function contarJogosPorPessoa(
  participantes: { participacaoId: string; nome: string }[],
  jogos: { participacaoId: string }[],
  minhaParticipacaoId?: string | null,
): PessoaComJogos[] {
  const contagem = new Map<string, number>();
  for (const j of jogos) contagem.set(j.participacaoId, (contagem.get(j.participacaoId) ?? 0) + 1);
  return participantes
    .map((p) => ({ participacaoId: p.participacaoId, nome: p.nome, jogos: contagem.get(p.participacaoId) ?? 0 }))
    .sort((a, b) => Number(b.participacaoId === minhaParticipacaoId) - Number(a.participacaoId === minhaParticipacaoId) || a.nome.localeCompare(b.nome, "pt-BR"));
}
