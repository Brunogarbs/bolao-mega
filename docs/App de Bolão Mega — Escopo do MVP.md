# App de Bolão Mega — Escopo do MVP

Dec 8, 2026 · @Bruno Gabriel da Silva

## Visão geral

Um app web (PWA) onde o organizador cria grupos e bolões, cada participante cadastra os próprios jogos, e o app confere o resultado e calcula a divisão do prêmio. Ele substitui a planilha do *Bolão Mega da Virada 2026*, que hoje já valida jogos, controla pagamentos e calcula quantos jogos cabem no valor arrecadado.

**O problema:** bolão entre amigos vive em planilha e grupo de WhatsApp. Ninguém sabe ao certo quem pagou, quais jogos foram feitos, se o bilhete existe e quanto cada um recebe se ganhar.

**Princípios que valem para todas as funcionalidades:**

- **O app não guarda dinheiro.** O pagamento vai por Pix direto para o organizador, e o app só registra quem pagou.
- **O app não registra apostas.** O organizador aposta na lotérica ou no app da Caixa, e o app guarda a foto/comprovante.
- **Transparência por padrão.** Todo participante do bolão vê os jogos, os pagamentos, os comprovantes e o rateio.

Os dois primeiros mantêm o produto como software de organização, fora da disputa jurídica sobre intermediação de apostas lotéricas (ver Riscos).

## Funcionalidades do MVP

O MVP tem oito funcionalidades. As seis primeiras da tabela foram pedidas explicitamente; as duas últimas vêm da planilha atual.

| # | Funcionalidade | O que faz | Quem usa |
| --- | --- | --- | --- |
| 1 | Cadastro e login | Conta com nome, usuário, e-mail e senha; recuperação de senha por e-mail | Todos |
| 2 | Grupos | Um usuário pode criar ou participar de vários grupos (família, trabalho, igreja); entrada por link de convite | Organizador cria, membros entram |
| 3 | Bolões com modalidade | Cada bolão define a quantidade de dezenas por jogo (6 a 20), o preço do jogo e o valor da cota | Organizador |
| 4 | Cópia de jogos entre grupos | Copiar jogos já cadastrados de um bolão para outro, inclusive de outro grupo | Organizador e participantes |
| 5 | Conferência do resultado | Busca o resultado por API ou aceita as 6 dezenas digitadas, e lista os jogos do que mais acertou para o que menos acertou | Todos |
| 6 | Rateio do prêmio | Organizador informa o valor total recebido, e o app divide entre os participantes | Organizador informa, todos veem |
| 7 | Controle de pagamento | QR Code Pix com a chave do organizador; o organizador marca quem pagou | Organizador |
| 8 | Comprovante da aposta | Upload da foto ou do PDF de cada bilhete, visível a todos do bolão | Organizador |

### Detalhes por funcionalidade

**Cadastro e login.** Campos: nome, nome de usuário (único), e-mail (único, confirmado por link) e senha. Senha com hash (ASP.NET Core Identity faz isso). Login social com Google pode vir depois.

**Grupos.** O grupo é a turma; o bolão é cada concurso que a turma joga. Um grupo pode ter vários bolões ao longo do tempo (Virada 2026, Mega acumulada de março...). Papéis: *dono* (criou o grupo), *admin* (pode organizar bolões) e *membro*.

**Bolões com modalidade.** Ao criar o bolão, o organizador escolhe:

- loteria e concurso (no MVP só Mega-Sena e Mega da Virada);
- dezenas por jogo, de 6 a 20; o preço é calculado (ver Regras de negócio);
- valor da cota e número máximo de cotas por pessoa;
- prazo para cadastrar jogos e para pagar.

**Cópia de jogos.** Na tela do bolão, "Importar jogos" lista bolões anteriores de qualquer grupo em que o usuário participa. Ele escolhe os jogos e eles são copiados para o bolão atual. Jogos com quantidade de dezenas diferente da modalidade do novo bolão ficam marcados para ajuste e não são importados como válidos.

**Conferência.** Depois do sorteio, o app busca o resultado automaticamente. Se a busca falhar, o organizador digita as 6 dezenas. A tela mostra os jogos ordenados por acertos (6, 5, 4...), com as dezenas acertadas destacadas e a faixa de prêmio (sena, quina, quadra).

**Rateio.** O organizador informa o valor total recebido. O app divide pelo número de cotas pagas e mostra quanto cada pessoa recebe. Fica registrado quem já recebeu.

## Regras de negócio

### Modalidades e preço do jogo

Um jogo de *n* dezenas equivale a todas as combinações de 6 dentro dele, então o preço é calculado, não cadastrado:

```latex
\text{preço}(n) = \binom{n}{6} \times \text{preço da aposta simples}
```

Com a aposta simples a R$ 6,00 (valor de 2026), a tabela fica assim ([fonte](https://www.dci.com.br/financas/loterias/mega-sena/quanto-custa-apostar-na-mega-da-virada-de-r-1-bilhao/)):

| Dezenas | Combinações de 6 | Preço (R$) |
| --- | --- | --- |
| 6 | 1 | 6,00 |
| 7 | 7 | 42,00 |
| 8 | 28 | 168,00 |
| 9 | 84 | 504,00 |
| 10 | 210 | 1.260,00 |
| 11 | 462 | 2.772,00 |
| 12 | 924 | 5.544,00 |
| 13 | 1.716 | 10.296,00 |
| 14 | 3.003 | 18.018,00 |
| 15 | 5.005 | 30.030,00 |
| 16 | 8.008 | 48.048,00 |
| 17 | 12.376 | 74.256,00 |
| 18 | 18.564 | 111.384,00 |
| 19 | 27.132 | 162.792,00 |
| 20 | 38.760 | 232.560,00 |

O preço da aposta simples fica numa tabela de configuração por loteria, porque a Caixa reajusta de tempos em tempos. O organizador pode sobrescrever o valor por jogo no bolão.

**Quantos jogos cabem:** `jogos = floor(arrecadado ÷ preço do jogo)` e `sobra = arrecadado − jogos × preço`, como na planilha atual.

### Validação de um jogo

Vem das fórmulas da planilha, agora no back-end:

1. Exatamente *n* dezenas, onde *n* é a modalidade do bolão.
2. Todas entre 1 e 60.
3. Nenhuma dezena repetida no mesmo jogo.
4. Jogo repetido no mesmo bolão (mesmas dezenas, em qualquer ordem) gera aviso. A chave é as dezenas ordenadas, como a coluna *Chave (auto)* da planilha.
5. Jogos só podem ser criados ou alterados antes do prazo do bolão.

### Conferência e ordenação

Para cada jogo: `acertos = |dezenas do jogo ∩ dezenas sorteadas|`. A lista sai em ordem decrescente de acertos e, no empate, pelo número do jogo.

Um jogo com mais de 6 dezenas pode ganhar várias faixas de uma vez. Com *n* dezenas e *k* acertos:

- senas = C(k, 6)
- quinas = C(k, 5) × C(n − k, 1)
- quadras = C(k, 4) × C(n − k, 2)

Exemplo: um jogo de 8 dezenas com 6 acertos ganha 1 sena, 12 quinas e 15 quadras. O app mostra essa contagem ao lado de cada jogo.

### Rateio do prêmio

O organizador informa o **valor total recebido**, já líquido. A divisão é por cota paga:

```latex
\text{valor por cota} = \frac{\text{valor total recebido}}{\text{cotas pagas}}
```

Cada pessoa recebe `valor por cota × cotas dela`. Quando todo mundo tem 1 cota, isso é o mesmo que dividir pelo número de pessoas. O app arredonda cada parte para baixo no centavo e mostra a sobra (os centavos que restam) para o organizador decidir o destino.

Quem não pagou até o prazo não entra no rateio. O app avisa isso na tela de pagamento antes do sorteio.

## Modelo de dados

&#91;embedded content: modelo de dados · 9 entidades\]

O jogo pertence a uma participação (quem entrou em qual bolão), então o autor e o bolão vêm juntos, e copiar jogos entre grupos é só criar novos jogos na participação do bolão de destino, guardando `CopiadoDeJogoId`. O resultado é por concurso, compartilhado por todos os bolões daquele concurso. Em Postgres, `Dezenas` pode ser `smallint[]` e o jogo guarda também o BolaoId (desnormalizado), com índice único em `(BolaoId, Chave)` para pegar jogo repetido.

## API

REST em ASP.NET Core, autenticação por JWT (o mesmo token serve o PWA e o app das lojas). Todas as rotas, menos cadastro, login e resultados públicos, exigem usuário logado e checam se ele é membro do grupo.

| Método | Rota | O que faz | Permissão |
| --- | --- | --- | --- |
| POST | `/auth/register` | Cria conta (nome, usuário, e-mail, senha) | Pública |
| POST | `/auth/login` | Devolve o token | Pública |
| POST | `/auth/forgot-password` | Envia link de redefinição | Pública |
| GET | `/groups` | Grupos do usuário | Logado |
| POST | `/groups` | Cria grupo | Logado |
| POST | `/groups/{id}/invites` | Gera link de convite | Admin |
| POST | `/invites/{code}/accept` | Entra no grupo | Logado |
| POST | `/groups/{id}/pools` | Cria bolão (concurso, dezenas por jogo, preço, cota, prazos) | Admin |
| GET | `/pools/{id}` | Bolão com resumo: participantes, pagos, arrecadado, jogos que cabem, sobra | Membro |
| POST | `/pools/{id}/shares` | Entra no bolão com N cotas | Membro |
| PATCH | `/pools/{id}/shares/{shareId}` | Marca pago / não pago | Admin |
| GET | `/pools/{id}/pix` | Payload Pix (copia e cola + QR) com a chave do organizador | Membro |
| POST | `/pools/{id}/games` | Cadastra jogo (valida as regras) | Membro, antes do prazo |
| PUT / DELETE | `/pools/{id}/games/{gameId}` | Altera ou remove jogo | Autor ou admin, antes do prazo |
| GET | `/me/games?excludePool={id}` | Jogos do usuário em outros bolões, para importar | Logado |
| POST | `/pools/{id}/games/import` | Copia jogos (lista de ids) para este bolão | Membro |
| POST | `/pools/{id}/tickets` | Envia foto ou PDF do bilhete | Admin |
| GET | `/draws/{lottery}/{contest}` | Resultado do concurso (cache local, busca externa se não tiver) | Pública |
| PUT | `/pools/{id}/result` | Informa as dezenas sorteadas manualmente | Admin |
| GET | `/pools/{id}/check` | Conferência: jogos por acertos (desc.), faixas ganhas | Membro |
| PUT | `/pools/{id}/prize` | Informa o valor total recebido | Admin |
| GET | `/pools/{id}/split` | Rateio por pessoa e sobra | Membro |
| PATCH | `/pools/{id}/split/{shareId}` | Marca como "recebeu" | Admin |

## Arquitetura e stack

&#91;embedded content: arquitetura · app, API, worker e serviços\]

Um único serviço .NET roda a API e o worker (`BackgroundService`), o que basta para o MVP e custa pouco para hospedar.

- **Back-end:** ASP.NET Core (Minimal APIs ou controllers), ASP.NET Core Identity, EF Core com PostgreSQL.
- **Front:** Next.js como PWA, desenhado primeiro para o celular (coluna única, botões grandes, teclado numérico para as dezenas), com Tailwind + shadcn/ui ou Ionic React. O participante chega por link no WhatsApp, então o app abre direto no navegador, sem instalar nada, e pode ser adicionado à tela inicial. Notificações via Web Push (no iPhone, só depois de adicionar à tela inicial).
- **Lojas de apps:** o mesmo código do PWA é empacotado com Capacitor para Play Store (taxa única de US$ 25) e App Store (US$ 99 por ano). Só vale quando houver organizadores pagando.
- **Resultados:** o worker consulta o portal de loterias da Caixa depois do horário do sorteio e grava em `Resultado`. Se falhar, tenta de novo; o admin pode sempre digitar as dezenas.
- **Pix:** o payload "copia e cola" (BR Code) é gerado no back-end a partir da chave do organizador e do valor da cota. Nenhum PSP nem conta intermediária.
- **Hospedagem:** Azure App Service, Railway ou Fly.io para a API; Postgres gerenciado; Azure Blob ou S3 para os comprovantes.

## Monetização

Cobrar pela organização, nunca pelo dinheiro apostado ou pelo prêmio. Porcentagem sobre arrecadação ou prêmio aproxima o app de intermediação de apostas.

| Plano | Preço (hipótese a testar) | O que libera |
| --- | --- | --- |
| Grátis | R$ 0 | 1 bolão ativo, até 10 participantes, conferência e rateio |
| Bolão Plus | R$ 9,90 a 19,90 por bolão | Participantes ilimitados, comprovantes, termo do bolão em PDF, lembretes de pagamento |
| Empresas | a partir de R$ 99 por evento | Vários grupos por equipe, relatório para RH, marca da empresa |

Quem paga é o organizador. Num bolão de 50 pessoas, R$ 19,90 sai por menos de R$ 0,40 por participante.

**O risco de receita é a sazonalidade:** a Mega da Virada é uma vez por ano. Para ter uso o ano todo: Mega-Sena acumulada, Lotofácil e Quina (mesma lógica, outras regras de dezenas) e, mais à frente, bolões de palpite em campeonatos.

## Roadmap e riscos

### Fases

1. **Virada 2026 (até 31/12):** usar a planilha atual com o grupo e anotar o que dói (pagamento, comprovante, conferência). Sem código novo.
2. **MVP (jan–mar/2027):** cadastro, grupos, bolões com modalidade, jogos com validação, cópia de jogos, conferência manual e por API, rateio. Testar com 3 a 5 grupos conhecidos.
3. **Pagamento e confiança:** Pix do organizador, comprovantes, termo em PDF, notificações.
4. **Lançamento pago:** plano Plus ligado antes de um concurso acumulado da Mega-Sena; medir quantos organizadores pagam; publicar nas lojas com Capacitor.
5. **Virada 2027:** campanha a partir de novembro/2027, plano Empresas.

### Riscos e questões em aberto

- **Jurídico:** a Caixa processa empresas que intermediam apostas, e a justiça ainda não decidiu de vez. O app fica fora disso enquanto não guarda dinheiro nem registra apostas. Validar o modelo com um advogado antes de cobrar.
- **API de resultados:** o endpoint público do portal de loterias da Caixa não é documentado e pode mudar ou bloquear. Por isso o resultado fica em cache local e a digitação manual é sempre possível.
- **Preço da aposta:** muda por reajuste da Caixa; fica em configuração, não no código.
- **Imposto e divisão do prêmio:** repassar prêmio entre participantes pode ter efeito tributário. O app só calcula; vale um aviso na tela de rateio sugerindo consultar um contador.
- **Dados pessoais (LGPD):** nome, e-mail e comprovantes. Política de privacidade e exclusão de conta desde o MVP.
- **Em aberto:** cotas fracionadas (meia cota)? Bolão pode ter jogos de tamanhos diferentes, ou um tamanho só por bolão (como está neste documento)?
