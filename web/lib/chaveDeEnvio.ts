/**
 * Uma chave para cada conteúdo enviado por uma tela. Repetir o envio (toque duplo, internet que caiu antes da resposta)
 * leva a mesma chave, e a Api devolve o que já criou em vez de criar outro. Conteúdo corrigido ganha chave nova.
 */
export function chavesDeEnvio() {
  const chaves = new Map<string, string | undefined>();
  return (conteudo: string): string | undefined => {
    // Sem https (celular acessando o computador de desenvolvimento) randomUUID não existe: segue sem a proteção.
    if (!chaves.has(conteudo)) chaves.set(conteudo, crypto.randomUUID?.());
    return chaves.get(conteudo);
  };
}
