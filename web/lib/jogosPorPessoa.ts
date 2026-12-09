export interface PessoaComJogos {
  usuarioId: string;
  nome: string;
  jogos: number;
}

/**
 * Quantos jogos cada participante fez, para o filtro. Quem ainda não jogou aparece com zero;
 * você vem primeiro e o resto em ordem alfabética.
 */
export function contarJogosPorPessoa(
  participantes: { usuarioId: string; nome: string }[],
  jogos: { autorId: string }[],
  euId?: string,
): PessoaComJogos[] {
  const contagem = new Map<string, number>();
  for (const j of jogos) contagem.set(j.autorId, (contagem.get(j.autorId) ?? 0) + 1);
  return participantes
    .map((p) => ({ usuarioId: p.usuarioId, nome: p.nome, jogos: contagem.get(p.usuarioId) ?? 0 }))
    .sort((a, b) => Number(b.usuarioId === euId) - Number(a.usuarioId === euId) || a.nome.localeCompare(b.nome, "pt-BR"));
}
