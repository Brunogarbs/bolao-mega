// Tipos das respostas da Api (espelham os records em src/Bolao.Api).

export type Papel = "Dono" | "Admin" | "Membro";
export type Loteria = "MegaSena" | "MegaDaVirada";
export type FonteDoResultado = "Api" | "Manual";

export interface Usuario {
  id: string;
  nome: string;
  usuario: string;
  email: string;
}

export interface GrupoResumo {
  id: string;
  nome: string;
  meuPapel: Papel;
  membros: number;
}

export interface Membro {
  usuarioId: string;
  nome: string;
  usuario: string;
  papel: Papel;
  entrouEm: string;
}

export interface BolaoResumo {
  id: string;
  nome: string;
  loteria: Loteria;
  concurso: number;
  dezenasPorJogo: number;
  valorPorPessoa: number;
  prazoParaJogos: string;
}

export interface Grupo {
  id: string;
  nome: string;
  meuPapel: Papel;
  membros: Membro[];
  boloes: BolaoResumo[];
}

export interface Convite {
  codigo: string;
  link: string;
  expiraEm: string;
}

export interface Participante {
  participacaoId: string;
  usuarioId: string;
  nome: string;
  pagou: boolean;
  pagoEm: string | null;
}

export interface Bolao {
  id: string;
  grupoId: string;
  nome: string;
  loteria: Loteria;
  concurso: number;
  dezenasPorJogo: number;
  precoDaApostaSimples: number;
  precoPorJogo: number;
  valorPorPessoa: number;
  prazoParaJogos: string;
  prazoParaPagamento: string;
  aceitaJogos: boolean;
  meuPapel: Papel;
  minhaParticipacaoId: string | null;
  participantes: Participante[];
  pagantes: number;
  arrecadado: number;
  jogosQueCabem: number;
  sobra: number;
  jogosCadastrados: number;
  jogosParaAjuste: number;
  valorDoPremio: number | null;
}

export interface Jogo {
  id: string;
  numero: number;
  dezenas: number[];
  chave: string;
  precisaDeAjuste: boolean;
  participacaoId: string;
  autorId: string;
  autorNome: string;
  copiadoDeJogoId: string | null;
  criadoEm: string;
}

export interface MeuJogo {
  jogoId: string;
  bolaoId: string;
  bolaoNome: string;
  grupoNome: string;
  loteria: Loteria;
  concurso: number;
  numero: number;
  dezenas: number[];
}

export type SituacaoDaImportacao = "importado" | "precisa_de_ajuste" | "repetido" | "nao_encontrado";

export interface ItemImportado {
  jogoId: string;
  situacao: SituacaoDaImportacao;
  novoJogoId: string | null;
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
  jogosParaAjusteNaoConferidos: number;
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
