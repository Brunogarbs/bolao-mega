import { chaveDe, type Cruzamento, type TextoDoBilhete } from "./bilhete";

/** O que foi lido de um bilhete, para comparar com os outros. */
export interface ConteudoDoBilhete {
  /** Um por jogo lido por inteiro. */
  chaves: string[];
  concursos: TextoDoBilhete["concursos"];
  /** Tem jogo com dezena ilegível: não dá para dizer que é igual a outro. */
  incompleto: boolean;
}

export interface BilheteLido extends ConteudoDoBilhete {
  nome: string;
}

export interface Repeticao {
  nome: string;
  /** O primeiro bilhete em que esses jogos apareceram. */
  original: string;
  /** Todos os jogos do bilhete já estavam no original: deve ser o mesmo comprovante. */
  inteiro: boolean;
  chaves: string[];
}

export function conteudoDe({ encontrados, semPar, concursos }: Cruzamento<{ chave: string }> & Pick<TextoDoBilhete, "concursos">): ConteudoDoBilhete {
  const semCadastro = semPar.map((s) => chaveDe(s.dezenas));
  return {
    chaves: [...new Set([...encontrados.map((j) => j.chave), ...semCadastro.filter((c) => c !== null)])],
    concursos,
    incompleto: semCadastro.includes(null),
  };
}

/** Os mesmos números em outro concurso são outra aposta. */
function mesmoConcurso(a: ConteudoDoBilhete, b: ConteudoDoBilhete) {
  return !a.concursos || !b.concursos || (a.concursos.de <= b.concursos.ate && b.concursos.de <= a.concursos.ate);
}

/** Bilhetes de `novos` com jogo que já estava em `anteriores` ou em outro novo antes dele. */
export function acharRepetidos(novos: BilheteLido[], anteriores: BilheteLido[] = []): Repeticao[] {
  return novos.flatMap((bilhete, i): Repeticao[] => {
    const antes = [...anteriores, ...novos.slice(0, i)].filter((b) => mesmoConcurso(b, bilhete));
    const igual = bilhete.chaves.length > 0 && !bilhete.incompleto && antes.find((b) => bilhete.chaves.every((c) => b.chaves.includes(c)));
    if (igual) return [{ nome: bilhete.nome, original: igual.nome, inteiro: true, chaves: bilhete.chaves }];

    const porOriginal = new Map<BilheteLido, string[]>();
    for (const chave of bilhete.chaves) {
      const original = antes.find((b) => b.chaves.includes(chave));
      if (original) porOriginal.set(original, [...(porOriginal.get(original) ?? []), chave]);
    }
    return [...porOriginal].map(([original, chaves]) => ({ nome: bilhete.nome, original: original.nome, inteiro: false, chaves }));
  });
}
