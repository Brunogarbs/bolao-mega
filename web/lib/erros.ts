// Erros da Api (ProblemDetails com "codigo") e as mensagens que o usuário vê.

const MENSAGENS_DE_JOGO: Record<string, string> = {
  QuantidadeDeDezenasDiferenteDaModalidade: "O jogo não tem a quantidade de dezenas do bolão.",
  DezenaForaDoIntervalo: "As dezenas devem estar entre 01 e 60.",
  DezenaRepetida: "Há dezena repetida no jogo.",
  JogoRepetidoNoBolao: "Já existe um jogo com essas dezenas neste bolão.",
  JogoRepetidoNaPlanilha: "Este jogo aparece mais de uma vez na planilha.",
  PrazoEncerrado: "O prazo para jogos deste bolão já acabou.",
};

export function mensagemDeErroDeJogo(codigo: string): string {
  return MENSAGENS_DE_JOGO[codigo] ?? codigo;
}

export class ErroDaApi extends Error {
  constructor(
    readonly status: number,
    readonly codigo: string | undefined,
    mensagem: string,
    /** Erros de validação por campo (400). */
    readonly campos: Record<string, string[]> = {},
    /** Códigos de erro de jogo (422 jogo_invalido). */
    readonly errosDeJogo: string[] = [],
  ) {
    super(mensagem);
    this.name = "ErroDaApi";
  }

  /** Primeira mensagem do campo, para mostrar abaixo do input. */
  campo(nome: string): string | undefined {
    return this.campos[nome]?.[0];
  }
}

interface Problema {
  status?: number;
  title?: string;
  detail?: string;
  codigo?: string;
  errors?: Record<string, string[]>;
  erros?: string[];
}

export function erroDaResposta(status: number, corpo: unknown): ErroDaApi {
  const problema = (typeof corpo === "object" && corpo !== null ? corpo : {}) as Problema;
  const errosDeJogo = Array.isArray(problema.erros) ? problema.erros : [];
  const campos = problema.errors ?? {};

  let mensagem = problema.detail;
  if (errosDeJogo.length > 0) mensagem = errosDeJogo.map(mensagemDeErroDeJogo).join(" ");
  else if (!mensagem && campos.geral?.length) mensagem = campos.geral.join(" ");
  else if (!mensagem && Object.keys(campos).length > 0) mensagem = "Confira os campos destacados.";
  if (!mensagem && status === 429) mensagem = "Muitas tentativas em pouco tempo. Espere um minuto e tente de novo.";
  if (!mensagem) mensagem = status >= 500 ? "Algo deu errado no servidor. Tente de novo." : "Não foi possível concluir a operação.";

  return new ErroDaApi(status, problema.codigo, mensagem, campos, errosDeJogo);
}

/** O pedido nem chegou ao site: sem internet ou sinal ruim. */
export const semConexao = () => new ErroDaApi(0, "sem_conexao", "Sem conexão. Confira sua internet e tente de novo.");

/**
 * O erro que deve tomar o lugar da tela. Com dados já carregados, uma falha passageira (rede, servidor) não apaga a
 * tela, para não perder o que a pessoa está preenchendo; só apaga se ela perdeu o acesso ou o bolão sumiu.
 */
export function erroQueImpede(erro: ErroDaApi | undefined, dados: unknown): ErroDaApi | undefined {
  if (!erro || dados === undefined) return erro;
  return [401, 403, 404].includes(erro.status) ? erro : undefined;
}

export function mensagemDe(erro: unknown): string {
  if (erro instanceof ErroDaApi) return erro.message;
  if (erro instanceof Error) return erro.message;
  return "Algo deu errado. Tente de novo.";
}
