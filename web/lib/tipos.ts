// Tipos das respostas da Api (espelham os records em src/Bolao.Api).

export type Papel = "Dono" | "Admin" | "Membro";
export type Loteria = "MegaSena" | "MegaDaVirada";
export type FonteDoResultado = "Api" | "Reserva" | "Manual";

export interface Usuario {
  id: string;
  nome: string;
  usuario: string;
  email: string;
}

export interface Membro {
  usuarioId: string;
  nome: string;
  usuario: string;
  papel: Papel;
}

export interface BolaoResumo {
  id: string;
  nome: string;
  loteria: Loteria;
  concurso: number;
  dezenasPorJogo: number;
  valorPorPessoa: number;
  prazoParaJogos: string;
  meuPapel: Papel;
  participantes: number;
  jogosCadastrados: number;
}

export interface Convite {
  codigo: string;
  link: string;
  expiraEm: string;
}

/** Convite que o usuário logado recebeu (GET /me/invites). */
export interface ConviteRecebido {
  codigo: string;
  bolaoId: string;
  bolao: string;
  loteria: Loteria;
  concurso: number;
  valorPorPessoa: number;
  convidadoPor: string;
  expiraEm: string;
}

/** Bolão achado na busca (GET /pools/search). */
export interface BolaoEncontrado {
  codigo: string;
  nome: string;
  loteria: Loteria;
  concurso: number;
  dezenasPorJogo: number;
  valorPorPessoa: number;
  prazoParaPagamento: string;
  soAcompanha: boolean;
  pessoas: number;
  organizador: string;
  situacao: "Nenhuma" | "NoBolao" | "Pendente" | "Recusado";
  bolaoId: string | null;
  podePedirEm: string | null;
}

/** Alguém quer entrar em um bolão que organizo (GET /join-requests). */
export interface PedidoParaAprovar {
  id: string;
  bolaoId: string;
  bolao: string;
  nome: string;
  usuario: string;
  pedidoEm: string;
}

/** Pedido meu ainda sem resposta (GET /me/join-requests). */
export interface MeuPedido {
  id: string;
  bolao: string;
  loteria: Loteria;
  concurso: number;
  pedidoEm: string;
}

export interface Participante {
  participacaoId: string;
  /** null: cadastrada pelo organizador sem conta, só com o nome. */
  usuarioId: string | null;
  nome: string;
  pagou: boolean;
  pagoEm: string | null;
}

export interface Bolao {
  id: string;
  codigo: string;
  apareceNaBusca: boolean;
  nome: string;
  loteria: Loteria;
  concurso: number;
  dezenasPorJogo: number;
  precoPorJogo: number;
  valorPorPessoa: number;
  prazoParaJogos: string;
  prazoParaPagamento: string;
  aceitaJogos: boolean;
  meuPapel: Papel;
  possoExcluir: boolean;
  temPix: boolean;
  minhaParticipacaoId: string | null;
  membros: Membro[];
  participantes: Participante[];
  pagantes: number;
  arrecadado: number;
  jogosQueCabem: number;
  sobra: number;
  jogosCadastrados: number;
  valorDoPremio: number | null;
}

export type TipoDeChavePix = "Celular" | "Cpf" | "Cnpj" | "Email" | "Aleatoria";

/** GET /pools/{id}/pix: a chave de quem recebe e o código já com o valor por pessoa. */
export interface Pix {
  tipo: TipoDeChavePix;
  chave: string;
  recebedor: string;
  valor: number;
  copiaECola: string;
}

/** Foto ou PDF de um bilhete apostado (GET /pools/{id}/tickets). */
export interface Bilhete {
  id: string;
  tipoDeConteudo: string;
  enviadoPor: string;
  enviadoEm: string;
  possoExcluir: boolean;
}

export interface Jogo {
  id: string;
  numero: number;
  dezenas: number[];
  chave: string;
  participacaoId: string;
  /** null: jogo de quem não tem conta. */
  autorId: string | null;
  autorNome: string;
  copiadoDeJogoId: string | null;
  /** Quando o organizador marcou que o jogo foi registrado na lotérica; null enquanto falta apostar. */
  apostadoEm: string | null;
}

export interface MeuJogo {
  jogoId: string;
  bolaoId: string;
  bolaoNome: string;
  loteria: Loteria;
  concurso: number;
  numero: number;
  dezenas: number[];
  apostadoEm: string | null;
}

type SituacaoDaImportacao = "importado" | "outro_tamanho" | "repetido" | "nao_encontrado";

export interface ItemImportado {
  jogoId: string;
  situacao: SituacaoDaImportacao;
}

export interface JogoDaPlanilha {
  linha: number;
  pessoa: string | null;
  dezenas: number[];
  texto: string;
  erros: string[];
}

export interface PreviaDaPlanilha {
  abas: string[];
  aba: number;
  colunas: { indice: number; letra: string; titulo: string | null; exemplo: string | null }[];
  colunasDasDezenas: number[];
  colunaDaPessoa: number | null;
  jogos: JogoDaPlanilha[];
  pessoas: { nome: string | null; jogos: number; participacaoId: string | null }[];
}

export interface JogoGravado {
  linha: number;
  jogoId: string | null;
  erros: string[];
}

export interface Resultado {
  loteria: Loteria;
  concurso: number;
  dezenas: number[];
  fonte: FonteDoResultado;
  dataDoSorteio: string | null;
  registradoEm: string;
}

export interface JogoConferido {
  jogoId: string;
  numero: number;
  participacaoId: string;
  autorId: string | null;
  autorNome: string;
  dezenas: number[];
  dezenasAcertadas: number[];
  acertos: number;
  senas: number;
  quinas: number;
  quadras: number;
}

export interface Conferencia {
  resultado: Resultado;
  jogos: JogoConferido[];
  totais: { senas: number; quinas: number; quadras: number };
  /** O digitado, só quem digitou; o da reserva, qualquer organizador; o oficial, ninguém. */
  possoCorrigir: boolean;
  possoLimpar: boolean;
  /** O sorteio foi antes do fim do prazo dos jogos: provável número de concurso errado. */
  sorteadoAntesDoPrazo: boolean;
}

export interface BuscaDoResultado {
  situacao: "Encontrado" | "NaoSorteado" | "Falhou" | "SorteadoAntesDoPrazo" | "CorrecaoMantida";
  dataDoSorteio: string | null;
}

export interface Rateio {
  valorTotalRecebido: number;
  pagantes: number;
  valorPorPessoa: number;
  sobra: number;
  partes: { participacaoId: string; nome: string; valor: number; recebidoEm: string | null }[];
  naoPagantes: { participacaoId: string; nome: string }[];
  aviso: string;
}

export const podeOrganizar = (papel: Papel | undefined) => papel === "Dono" || papel === "Admin";
