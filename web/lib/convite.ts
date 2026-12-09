/** Código do convite, se o destino guardado para depois do login for um. É o que segue com o cadastro até a confirmação do e-mail. */
export function codigoDoConvite(voltar: string | null): string | undefined {
  return voltar?.match(/^\/convite\/([\w-]{1,32})$/)?.[1];
}
