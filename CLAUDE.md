# Bolão Mega

App para organizar bolões da Mega-Sena entre amigos: bolões, pessoas, jogos, conferência e rateio.
Escopo completo do MVP: [docs/App de Bolão Mega — Escopo do MVP.md](docs/App%20de%20Bolão%20Mega%20—%20Escopo%20do%20MVP.md).
Leia o escopo antes de implementar qualquer regra de negócio; em caso de conflito, o escopo vence e a divergência deve ser apontada.

## Princípios do produto (não negociáveis)

- O app **não guarda dinheiro**: Pix vai direto para o organizador; o app só registra quem pagou.
- O app **não registra apostas**: guarda apenas foto/PDF do bilhete.
- Nada de cobrar porcentagem sobre arrecadação ou prêmio.

## Decisões que divergem do escopo

- **Valor único por pessoa (dez/2026):** por ora todo participante paga o mesmo valor (ex.: R$ 50,00) e não há cotas múltiplas nem fracionadas. Arrecadado = valor por pessoa × pagantes (`Arrecadacao.Total`); rateio = total ÷ pagantes, igual para todos. Onde o escopo fala em "cota" e "número máximo de cotas por pessoa", leia "participação" com valor fixo. Se cotas voltarem, o rateio passa a ser proporcional às cotas.
- **Jogo repetido é bloqueado dentro do bolão (dez/2026):** o escopo dizia "gera aviso"; agora é erro (`ErroDeJogo.JogoRepetidoNoBolao`) e o banco garante com índice único `(BolaoId, Chave)`. A checagem é só dentro de cada bolão: outro bolão do mesmo grupo e outros grupos podem ter o mesmo jogo, então repetir números em concursos futuros e importar jogos continuam funcionando.

- **Grupo e bolão são a mesma coisa para o usuário (dez/2026):** o escopo previa um grupo com vários bolões; agora cada bolão tem as próprias pessoas. O `Grupo` continua no domínio só como a lista interna de membros e papéis, um para um com o bolão (índice único em `boloes.grupo_id`), criado e excluído junto com ele. Não há rotas `/groups`; convite e papéis ficam em `/pools/{id}`. Aceitar o convite já cria a participação (depois do prazo de pagamento a pessoa só acompanha); quem cria o bolão escolhe se participa. Onde estas notas falam em "membro do grupo", leia "pessoa do bolão".
- **Um tamanho de jogo por bolão (dez/2026):** todo jogo tem exatamente `dezenasPorJogo` dezenas (`Jogo` lança se não tiver). A importação ignora os de outro tamanho (`outro_tamanho`), em vez de marcar para ajuste como no escopo; `PrecisaDeAjuste` não existe mais.
- **Importar planilha (dez/2026):** não há modelo obrigatório. `POST /pools/{id}/games/spreadsheet` (multipart, .xlsx/.csv, 2 MB, 2.000 linhas) detecta aba, colunas e nomes e devolve uma prévia sem gravar; `POST /pools/{id}/games/batch` grava o que foi conferido, revalidando tudo. O organizador pode gravar jogos em nome de qualquer participante (no escopo cada um só cadastra os seus); membro só grava os próprios. Na dúvida a detecção deixa a linha com erro, nunca corta dezenas em silêncio.
- **Convidar por usuário ou e-mail (dez/2026):** além do link, o organizador convida em `POST /pools/{id}/invites/email`. Sempre vai e-mail; quem tem conta confirmada também vê o convite na tela inicial (`GET /me/invites`, recusa em `DELETE /me/invites/{bolaoId}`). Pelo usuário a resposta diz se ele existe ou já está no bolão; **pelo e-mail é sempre 202**, para não revelar contas. Limites: 50 por dia para quem convida (`MaximoPorDia`) e um por minuto para cada endereço. O e-mail de quem não tem conta não é gravado. O cadastro leva o código do convite até o link de confirmação, e confirmar o e-mail (`/auth/confirm-email` com `convite`) já põe a pessoa no bolão: o link do e-mail costuma abrir em outro navegador, onde a volta ao convite se perderia.
- **Buscar bolão e pedir para entrar (dez/2026):** `GET /pools/search?q=` acha pelo `Codigo` (8 hexadecimais gerados pelo banco, aceita hífen e minúsculas; acha qualquer bolão) ou por parte do nome (`NomeDeBusca`, sem acentos; só com `ApareceNaBusca`, desligado por padrão, e antes do prazo de pagamento). A resposta não traz jogos, pessoas nem o Id do bolão para quem está de fora. O código nunca dá acesso: `POST /join-requests` cria um `PedidoDeEntrada`, avisa por e-mail **quem criou** e aparece no site (sininho, início e resumo) para todo organizador, que responde em `/join-requests/{id}/approve` ou `/reject`. Aprovado recebe e-mail e entra por `EntradaNoBolao`, igual ao convite; recusado não recebe e-mail e só pede de novo após 7 dias (`EsperaAposRecusa`). Limite de 20 pedidos por dia por pessoa.
- **Resultado oficial sem worker (dez/2026):** o escopo previa um worker, mas a Api gratuita dorme; a busca na Caixa acontece quando alguém abre a conferência (`POST /pools/{id}/result/official`, qualquer pessoa do bolão). O buscado é gravado por concurso (`Resultado.BolaoId` nulo), vale para todos os bolões dele e não se limpa. O digitado vale só no bolão de quem digitou (senão um desconhecido inventaria o resultado dos outros) e só depois do prazo dos jogos; `Resultado.QueVale` escolhe: Caixa, correção da reserva, reserva, digitado. Leia sempre por `ResultadoDoBolao`. Se o sorteio foi antes do dia do prazo dos jogos (`SorteadoAntesDoPrazo`), é número de concurso errado: avisa e não grava. `DELETE /pools/{id}/result` limpa só o digitado, por qualquer organizador do bolão. A rota pública `GET /draws` do escopo foi removida: o site não usava.
- **Jogos travados com o resultado (dez/2026):** com resultado conhecido, nenhuma rota de jogos grava, mesmo com prazo aberto (`concurso_sorteado`). `ResultadoDoBolao.TravaDosJogosAsync` confere o prazo e o resultado: rota nova de jogos precisa chamá-la. Bolão com jogos também não pode passar para um concurso cujo resultado saiu antes do prazo dele, senão trocar o concurso e voltar reabriria os jogos.
- **Reserva do resultado (dez/2026):** a Caixa recusa o servidor do site (403), então, se ela falhar, vale a Loterias API (`ConsultaNaLoteriasApi`, serviço de terceiro que só recebe o número do concurso), gravada como `FonteDoResultado.Reserva`. Não é oficial e a tela diz isso: vale mais que o digitado antes dela, o organizador pode corrigir no próprio bolão, e a correção (`CorrigeAReserva`) só cede à Caixa.
- **Excluir conta (dez/2026, LGPD):** `POST /me/delete` com a senha. A linha do usuário fica, anonimizada (`Usuario.Anonimizar`, `ExcluidaEm`), porque os jogos e pagamentos em bolões dos outros continuam como "Conta excluída". Bolão em que a pessoa está sozinha vai junto; se ela criou bolão com mais gente, precisa excluí-lo antes (`conta_com_boloes`). Token de conta excluída é recusado em toda requisição.
- **Editar bolão (dez/2026):** `PUT /pools/{id}` (dono ou admin) corrige nome, loteria, concurso, dezenas, valor e prazos. Travas em `BolaoDoGrupo.Editar`: dezenas por jogo só sem jogos, valor só sem pagantes, prazo de jogos não muda se o concurso atual ou o novo já tem resultado. O concurso pode ser corrigido a qualquer momento, com a ressalva de "Jogos travados com o resultado".
- **Sair do bolão e remover pessoas (dez/2026):** `DELETE /pools/{id}/members/{usuarioId}` serve para os dois. Organizador remove membro comum, só o dono remove admin, e o dono não sai (exclui o bolão); ver `Grupo.PodeRemover`. Apaga a participação e os jogos, então `BolaoDoGrupo.GarantirQuePodeSair` impede quem está como pago (o organizador devolve e desfaz antes) e quem tem jogos depois do prazo (podem ter sido apostados). Remover alguém revoga os links de convite abertos, senão a pessoa voltaria por eles; sair por conta própria não revoga. Ninguém é avisado por e-mail.
- **Pix do bolão (dez/2026):** `GET/PUT/DELETE /pools/{id}/pix`. A chave (`ChavePix`, com o tipo informado pela pessoa, porque 11 dígitos podem ser CPF ou celular) fica no bolão e **só quem criou muda**, nem admin, para ninguém desviar os pagamentos. `PixCopiaECola` monta o BR Code estático com o valor por pessoa. Pagar não marca como pago: o organizador confere e marca. O QR Code do escopo ainda não existe no front.
- **Bilhetes (dez/2026):** `/pools/{id}/tickets`: organizador anexa foto ou PDF, todos do bolão abrem, exclui quem enviou ou quem criou o bolão. O conteúdo fica no Postgres (`ArquivoDoComprovante`, tabela separada), não em Blob/S3 como no escopo, porque a hospedagem gratuita não tem disco. Limites em `Comprovante`: 4 MB por arquivo (a Vercel corta em 4,5 MB), 20 arquivos e 20 MB por bolão, 40 MB por pessoa. Um bolão pode ter outra quantidade em `Bilhetes:MaximoPorBolao` (`appsettings.json`, pelo Id); os MB não mudam. O tipo vem dos bytes (`TipoDoArquivo`), nunca do que o navegador diz. O front refaz a foto antes de enviar (`lib/foto.ts`), o que reduz o tamanho e tira a localização.
- **Jogo apostado (dez/2026):** cada jogo tem `Jogo.ApostadoEm` (nulo = falta apostar), só um controle de quais números já foram registrados na lotérica; o app continua sem fazer aposta. Só organizador marca e desmarca, um, vários ou todos (`PUT /pools/{id}/games/played`, `{ jogoIds, apostado }`), mesmo depois do prazo e do resultado. Jogo apostado não muda nem sai (`jogo_apostado`, `Jogo.GarantirQuePodeMudar`) e prende a pessoa no bolão (`GarantirQuePodeSair`) até alguém desmarcar.
- **Ler os jogos do bilhete (dez/2026):** ao anexar (ou em "Conferir jogos com os bilhetes", que lê todos), o front lê a foto por OCR (Tesseract) ou o texto do PDF (pdf.js) no próprio aparelho (`lib/leitorDeBilhete.ts`), sem serviço externo, e cruza com os jogos (`lib/bilhete.ts`). Entende o bilhete da lotérica (`02 07 16`), o comprovante do app da Caixa (`Aposta A: 2 - 7 - 16`), o das Loterias Online (`02 | 07 | 16`) e o print de "Apostas da compra", com as dezenas em círculos (`lib/circulos.ts` isola o miolo de cada um antes do OCR). Só vem selecionado o jogo com todas as dezenas iguais e do concurso do bolão; o que difere em uma dezena ou tem dezena ilegível é só sugestão. Nada é marcado sem o organizador confirmar, e a marcação usa `PUT /pools/{id}/games/played`; a leitura nunca desmarca sozinha: ao conferir todos os bilhetes, os marcados que não apareceram em nenhum podem ser selecionados (nenhum vem selecionado) e desmarcados ali mesmo. Bilhete com jogo que já está em outro é avisado (`lib/bilhetesRepetidos.ts`), pelas dezenas e não pelo arquivo, porque a Caixa gera um PDF diferente a cada download; ao anexar, os anteriores são lidos em segundo plano, depois do resultado, e nada é recusado (pode ser aposta em dobro). O texto lido não é gravado. Os arquivos do leitor são copiados para `public/leitor` (fora do git) no `predev`/`prebuild`, e só essa pasta tem `wasm-unsafe-eval` na CSP.
- **Enviar jogos no WhatsApp (dez/2026):** link `wa.me` com o texto dos jogos, por pessoa (`lib/whatsapp.ts`). Na aba Jogos há um botão para os faltantes (sem `apostadoEm`) e outro para os apostados, e os dois respeitam o filtro por pessoa; na conferência dos bilhetes, só os faltantes. Qualquer pessoa do bolão pode enviar, porque já vê os jogos. O app não envia nada: abre o WhatsApp e a pessoa escolhe para quem. Lista grande é cortada dizendo quantos ficaram de fora.
- **Pessoa sem conta (dez/2026):** o organizador cadastra alguém só pelo nome (`POST /pools/{id}/people`, `Participacao.SemContaComNome`; `UsuarioId` nulo e `Nome` preenchido, um ou outro, garantido por check) e registra os jogos (`POST /games` com `participacaoId`, só organizador para outra pessoa) e o pagamento dela; entra no rateio como todos. Mesmo prazo de quem entra com conta, e nome igual a outro do bolão é recusado (`nome_repetido`). Remove em `DELETE /pools/{id}/people/{participacaoId}`, com as regras de quem sai. `POST .../people/{participacaoId}/link` gera um convite pessoal (`Convite.ParticipacaoId`, 30 dias, vale uma vez, o novo revoga o anterior): quem entra por ele, inclusive pelo cadastro com convite, fica com a participação (`EntradaNoBolao`), mesmo depois do prazo; quem já participa com a conta recebe 422. Nome de participante vem da conta ou da participação: nas consultas use `p.Nome ?? nome da conta`, nunca `Join` com `Users` (sumiria quem não tem conta). No front, filtro por pessoa é pela participação, não pelo usuário.
- **Excluir bolão (dez/2026):** só quem criou (`PodeSerExcluidoPor`), nem admin. Apaga pessoas, convites, participações, jogos e comprovantes; o `Resultado` buscado fica, porque é compartilhado; o digitado vai junto.

## Estrutura

```
Bolao.sln
src/Bolao.Domain   regras de negócio puras (sem EF, sem ASP.NET, sem I/O)
src/Bolao.Infra    EF Core + PostgreSQL, integrações externas (resultado da Caixa, storage)
src/Bolao.Api      ASP.NET Core (REST + JWT) e worker (BackgroundService)
tests/Bolao.Tests        xUnit do domínio (rápidos, sem I/O)
tests/Bolao.Infra.Tests  integração com Postgres real via Testcontainers (precisa do Docker rodando)
tests/Bolao.Api.Tests    ponta a ponta: Api real (WebApplicationFactory) + Postgres via Testcontainers
web/               front Next.js 16 (PWA, mobile first), fala com a Api por um proxy (BFF)
Dockerfile, render.yaml  produção gratuita: Api no Render, Postgres no Neon, site na Vercel (passo a passo em docs/publicar.md)
docker-compose.yml Postgres local (db/usuário `bolao`, senha `bolao_dev`, porta 5432) e Mailpit (SMTP 1025, tela 8025)
```

Dependências: `Api → Infra → Domain`; `Api → Domain`. **Domain não referencia nada.** O front (`web/`) só conhece a Api por HTTP.

Ainda não implementado (fora desta fase): QR Code do Pix e refresh token.

## Comandos

```powershell
docker compose up -d --wait   # Postgres e Mailpit (e-mails em http://localhost:8025)
dotnet tool restore            # dotnet-ef local (dotnet-tools.json)
dotnet ef database update --project src/Bolao.Infra
dotnet build
dotnet test                    # domínio + integração (Docker obrigatório)
dotnet test tests/Bolao.Tests  # só domínio
dotnet run --project src/Bolao.Api   # http://localhost:5131 ; GET /health checa o Postgres
```

Front (`web/`, Node 20+; precisa da Api rodando em `API_URL`, ver `web/.env.example`):

```powershell
cd web; npm install; copy .env.example .env.local
npm run dev        # http://localhost:3000
npm test           # Vitest (lib/)
npm run lint
npm run build      # também checa os tipos
```

Exemplos de chamadas em `src/Bolao.Api/Bolao.Api.http`. Em desenvolvimento os e-mails caem no Mailpit (http://localhost:8025); nada sai da máquina. Para enviar de verdade, sobrescreva a seção `Email` com `dotnet user-secrets` (ver "E-mail").

Nova migration (o `dotnet ef` usa `BolaoDbContextFactory`, sem subir a Api):

```powershell
dotnet ef migrations add NomeDaMudanca --project src/Bolao.Infra --output-dir Persistencia/Migrations
```

O teste `Modelo_nao_tem_mudancas_sem_migration` falha se o modelo mudar sem migration.

Alvo é `net9.0` (definido em `Directory.Build.props`, junto com `Nullable`, `ImplicitUsings` e `TreatWarningsAsErrors`). A máquina atual só tem SDK 8 e 10; o SDK 10 compila `net9.0` e os testes rodam no runtime 9.

## Convenções de código

- **Idioma:** domínio em português, usando os termos do escopo (Jogo, Dezenas, Bolão, Participação, Arrecadação, Rateio, Sena/Quina/Quadra, Chave). Sem acentos em identificadores. Rotas da API em inglês, como na tabela do escopo (`/pools/{id}/games`).
- **Domínio puro e determinístico:** nada de `DateTime.Now`, aleatoriedade em regra, I/O ou configuração dentro de `Bolao.Domain`. Hora atual (`agora`) e preço da aposta simples entram como parâmetro; fora do domínio, a hora vem de `TimeProvider` (registrado na Infra). A única exceção é o Id das entidades, gerado em `Entidade` com `Guid.CreateVersion7()`.
- **Preço da aposta simples nunca é constante no código**: vem de configuração por loteria (a Caixa reajusta). O domínio só sabe calcular `C(n,6) × preço`.
- **Dinheiro é `decimal`**, sempre em centavos exatos. No rateio a parte de cada pessoa é **truncada** no centavo (`Dinheiro.TruncarNoCentavo`) e a diferença vira `Sobra`, nunca arredondada para cima.
- **Combinatória é inteira e exata** (`Combinatoria.Combinacoes`, `long`, `checked`); nunca use `double` para C(n,k).
- **Erros esperados vs. exceções:**
  - Entrada de usuário que pode falhar normalmente (validação de jogo) → resultado com lista de erros (`ValidacaoDeJogo`), sem exceção.
  - Violação de regra de negócio que impede a operação (resultado inválido, rateio sem pagantes) → `RegraDeNegocioException`.
  - Erro de programação/configuração (modalidade fora de 6–20, preço ≤ 0) → `ArgumentException`/`ArgumentOutOfRangeException`.
- Não há limite de produto para valores em dinheiro (a Virada passa de R$ 1 bilhão). O único teto é o que a coluna guarda (`Dinheiro.Maximo`, `Dinheiro.MaximoDoPrecoDaAposta`), conferido no domínio para não virar erro 500.
- Jogo repetido no mesmo bolão é **erro** (ver decisões acima). A chave é dezenas ordenadas com dois dígitos e hífen (`04-08-15-16-23-42`), gerada por `ChaveDoJogo.Gerar`.
- Prazo: jogo pode ser criado/alterado somente se `agora < prazo`.
- Records imutáveis para resultados; classes estáticas para cálculos sem estado. Mantenha um arquivo por conceito, agrupado por pasta (`Comum`, `Grupos`, `Boloes`, `Participacoes`, `Jogos`, `Importacao`, `Conferencia`, `Resultados`, `Comprovantes`, `Loterias`, `Pagamentos`, `Rateio`).
- **Entidades:** herdam de `Entidade`; setters privados, construtor privado sem parâmetros para o EF e construtor/fábrica pública que valida invariantes. Mudanças de estado por métodos (`MarcarPago`, `InformarPremio`). Nenhum atributo de EF no domínio: todo mapeamento fica em `Bolao.Infra/Persistencia/Configuracoes`.
- A entidade do bolão se chama `BolaoDoGrupo`, porque `Bolao` colide com o namespace raiz. Não crie tipos chamados `Bolao`.
- Entidades referenciam o usuário só por `Guid` (`UsuarioId`, `DonoId`...). O `Usuario` do Identity vive na Infra.

## Testes

- Toda regra de negócio nova vem com testes em `tests/Bolao.Tests`, espelhando a pasta do domínio (`Jogos/ValidadorDeJogoTests.cs`).
- Rota nova ou mudança de comportamento da Api vem com teste em `tests/Bolao.Api.Tests` (fluxo HTTP real: `Usuarios.CriarAsync`, `Cenarios.TurmaAsync/BolaoAsync`, relógio `api.Relogio.Advance(...)` para prazos, e-mails em `api.Emails`). Os testes da Api rodam em sequência (uma coleção), então adiantar o relógio é seguro: crie prazos a partir de `api.Relogio.GetUtcNow()`.
- Mapeamento, constraint ou consulta nova vem com teste em `tests/Bolao.Infra.Tests` contra o Postgres do Testcontainers (nunca SQLite nem InMemory). Use `Cenario.CriarAsync` e Ids novos por teste; não há limpeza entre testes.
- Datas de teste são fixas (`Cenario.Agora`), nunca `DateTimeOffset.Now`.
- Nome do teste em português descrevendo o comportamento: `Dezena_repetida_e_erro`.
- Use os exemplos do escopo como casos de teste (tabela de preços, jogo de 8 dezenas com 6 acertos = 1 sena, 12 quinas, 15 quadras).
- Valores `decimal` em `[InlineData]` vão como string e são lidos com `CultureInfo.InvariantCulture`.
- `dotnet test` precisa passar sem avisos antes de considerar uma tarefa concluída.

## Api

- **Minimal APIs**, um arquivo de endpoints por área (`Autenticacao`, `Boloes` com `PessoasEndpoints` para convites e papéis, `Jogos`, `Resultados`), com métodos `Map*` chamados no `Program.cs`. Rotas em inglês (tabela do escopo); JSON em camelCase com enums como texto (`"MegaSena"`, `"Admin"`).
- Os endpoints usam o `BolaoDbContext` direto (sem repositórios nem camada de aplicação por enquanto) e delegam toda regra ao domínio. Hora atual sempre de `TimeProvider` (os testes usam um relógio falso para prazos).
- **Autenticação:** JWT HMAC-SHA256 (`OpcoesJwt`, seção `Jwt`). Claims `sub` (Id do usuário), `unique_name`, `email`, `name`; `MapInboundClaims = false`, então leia o usuário com `principal.UsuarioId()`. Política fallback exige login em tudo: rota pública precisa de `.AllowAnonymous()` explícito.
  - `Jwt:Chave` (≥ 32 bytes) só existe no `appsettings.Development.json`; em qualquer outro ambiente vem de `Jwt__Chave` e a Api não sobe sem ela.
  - Validade padrão de 7 dias (ainda não há refresh token). O token é emitido com o relógio do sistema, não com o `TimeProvider`, porque o JwtBearer valida com o relógio do sistema.
  - O token leva `versao`, um resumo do `SecurityStamp`, conferido a cada requisição: trocar a senha derruba todas as sessões, e qualquer outra mudança do stamp também derrubaria.
  - Confirmar o e-mail pede o link **e a senha**, para ninguém ativar sem querer a conta que outra pessoa criou com o seu endereço. "Esqueci a senha" funciona sem e-mail confirmado e já o confirma: é a saída do dono do endereço.
  - Login por usuário ou e-mail; exige e-mail confirmado; bloqueio após 10 senhas erradas (5 min), que redefinir a senha libera. `/auth/*` tem limite de requisições por IP (`LimiteDeRequisicoes:AutenticacaoPorMinuto`).
  - Respostas que não revelam contas: usuário inexistente, senha errada e conta bloqueada dão o mesmo 401, com o mesmo tempo de cálculo (durante o bloqueio nem a senha certa muda a resposta); `forgot-password` e `resend-confirmation` sempre 202; "e-mail não confirmado" só aparece depois da senha certa.
- **E-mail:** SMTP genérico com MailKit (`Bolao.Infra/Email`, seção `Email`: `Servidor`, `Porta` 587, `Seguranca` `StartTls`/`Ssl`/`Nenhuma`, `Usuario`, `Senha`, `Remetente`). Sem configuração a Api não sobe; `Email:SomenteLog=true` só para testes. Senha nunca no repositório: `dotnet user-secrets` em desenvolvimento, `Email__Senha` em produção.
  - `IEnviadorDeEmail` só enfileira (`FilaDeEmails`, em memória): entrega em segundo plano com até 3 tentativas, para o cadastro não depender do servidor e o tempo de resposta não revelar contas. Nunca logue o corpo: tem o token.
  - No máximo um e-mail de cada tipo por minuto por conta (`IntervaloEntreEmails`); a resposta continua 202. Nome de usuário e de bolão só entram no e-mail se parecerem nome (`NomeEmEmail`), porque o destinatário pode ser terceiro. Todo e-mail usa `ModeloDeEmail` (texto puro e HTML).
- **Limites de uso** (`LimitesDeUso`, seção `LimiteDeRequisicoes`): toda rota tem limite por pessoa, ou por IP sem login (`GeralPorMinuto`, 300), somado aos próprios de `/auth/*` e da planilha; 429 vem com `muitas_requisicoes`. Só `/health/live` fica de fora. Corpo até 1 MB; rota que recebe arquivo declara o seu com `.ComEnvioDeAte(...)`, senão dá 413 `envio_muito_grande`. Esse limite é do Kestrel: teste com `FabricaComKestrel`.
- **Tetos:** 2.000 jogos por bolão e 50 bolões criados por pessoa (`BolaoDoGrupo.MaximoDeJogos`, `MaximoPorCriador`). Rota nova que grava jogo chama `GarantirQueJogosCabem`.
- **Uma gravação por vez em cada bolão** (`TravaDoBolao`): rota que grava em `/pools/{id}` leva `.UmaGravacaoPorVez()`, que abre a transação e trava a linha do bolão; um teste cobra das novas. Não use em rota que consulta serviço externo. Limite que soma os bolões da pessoa usa também `TravarPessoaAsync`, sempre depois da trava do bolão.
- **Envio repetido:** criar bolão e anexar bilhete aceitam `chaveDeEnvio` (UUID gerado pelo site, `lib/chaveDeEnvio.ts`). A mesma chave da mesma pessoa devolve 200 com o Id já criado, em vez de criar outro.
- **Limite por IP:** use `IpDoCliente.Obter`. Os usuários chegam pelo servidor do front, que informa o IP em `X-Cliente-Ip` e prova que é ele com `X-Segredo-Do-Front` (`App:SegredoDoFront` = `SEGREDO_DO_FRONT` no front); sem o segredo certo vale o IP da conexão.
- **Acesso:** use `Acesso` (`BolaoAsync` para qualquer pessoa do bolão, `ParaOrganizarAsync` para organizador). Quem não é do bolão recebe **404** (não revela que ele existe); membro sem papel suficiente recebe **403**. Criar bolão é livre para quem está logado; organizar (convidar, marcar pagamento, informar resultado/prêmio) é Dono ou Admin; só o Dono define admins.
- **Erros:** sempre ProblemDetails com campo `codigo` estável em snake_case (`jogo_invalido`, `prazo_encerrado`, `premio_nao_informado`...). Formato de requisição → 400 `ValidationProblem` por campo (`Validacao`); regra de negócio → 422 (`RegraDeNegocioException` vira `regra_de_negocio` no `TratadorDeExcecoes`); jogo inválido → 422 `jogo_invalido` com `erros` = nomes do enum `ErroDeJogo`; violação de índice único → 409 (exceto `(bolao_id, chave)`, que vira `JogoRepetidoNoBolao`).
- **Planilhas:** leitura do arquivo em `Bolao.Infra/Planilhas` (ExcelDataReader para .xlsx, leitor próprio para .csv); interpretação em `Bolao.Domain/Importacao`. `InvariantGlobalization` está ligado: `string.Normalize` não separa acentos, use `BuscaDeNome`.
- **Consultas EF:** filtre e ordene na entidade ou em tipo anônimo **antes** de projetar para records de resposta (o EF não traduz `Where`/`OrderBy` sobre propriedades de record construído pelo construtor).
- **Resultado:** o buscado é compartilhado entre bolões; o digitado é do bolão e qualquer organizador dele corrige. O oficial prevalece e não aceita digitação.
- **Limite da planilha:** `POST /games/spreadsheet` tem limite por pessoa (`LimiteDeRequisicoes:PlanilhaPorMinuto`). Na detecção, compare nomes com `BuscaDeNome.Indexar`, nunca célula a célula com todas as pessoas.

## Banco

- PostgreSQL 17 via EF Core 9 + Npgsql; ASP.NET Core Identity (`IdentityUserContext<Usuario, Guid>`, sem as tabelas de papéis: os papéis são os de `membros_do_grupo`). Registro em `AddInfra(configuration)`.
- **Nomes em snake_case** (`EFCore.NamingConventions`), inclusive as tabelas do Identity (`usuarios`, `usuario_tokens`...). Check constraints são SQL cru: escreva os nomes de coluna em snake_case.
- Ids gerados no domínio (`ValueGeneratedNever`): para inserir, `Add` explícito ou adicionar à coleção de um agregado carregado.
- `DateTimeOffset` → `timestamptz`, sempre gravado em UTC (conversor global no `BolaoDbContext`); ao ler, o offset é zero.
- Dinheiro `numeric(12,2)`; preço da aposta simples `numeric(10,2)`. Enums gravados como texto.
- `Dezenas` como `integer[]` (consultas por elemento funcionam: `j.Dezenas.Contains(42)`).
- Jogo guarda `BolaoId` desnormalizado, com FK composta `(participacao_id, bolao_id)` para a participação, garantindo que é o mesmo bolão dela. `(BolaoId, Numero)` e `(BolaoId, Chave)` são únicos. O validador acusa o repetido antes; o índice cobre cadastros simultâneos (tratar `DbUpdateException` de violação única como `JogoRepetidoNoBolao`).
- E-mail único também no banco (`ix_usuarios_normalized_email`), além da regra do Identity.
- Resultado buscado é único por `(Loteria, Concurso)`; o digitado, por `(BolaoId, Loteria, Concurso)` (índices parciais).
- Chaves do Data Protection ficam na tabela `data_protection_keys` (tokens de e-mail/senha sobrevivem a reinício e a várias instâncias).
- `precos_da_aposta` vem carregada com R$ 6,00 (Mega-Sena e Mega da Virada) pela migration inicial. Reajustes são atualização de dado, não migration nova.
- Exclusões: filhos de agregado em cascata (membros, convites, participações, jogos, comprovantes); referências a usuário e grupo→bolão são `Restrict`.
- Connection string de desenvolvimento em `src/Bolao.Api/appsettings.Development.json` (`ConnectionStrings:Bolao`). Segredos de produção nunca no repositório.

## Produção

- Push na `main` publica a Api (Render, `render.yaml`) e o site (Vercel, raiz `web`). O banco é o Neon. A Api só migra ao subir com `Banco:MigrarAoIniciar=true`, ligado no `render.yaml` porque o plano gratuito não roda comando antes de publicar; onde der, prefira `dotnet Bolao.Api.dll --migrar`. Migration precisa funcionar com a versão anterior da Api, que segue no ar durante a troca. Para remover coluna, primeiro publique a Api sem ela no modelo (propriedade sombra também conta: o EF a cita em toda consulta) e só depois o `DROP COLUMN`.
- A Api dorme com 15 minutos sem uso (memória, fila de e-mails e limite por IP zeram) e acorda em até 1 minuto. No front, chamada à Api passa por `comEspera` (`lib/espera.ts`), que mostra o aviso; nos route handlers, use `chamarApi`.
- `/health/live` não toca no banco e é o que a hospedagem consulta: mantenha assim, senão o Neon nunca descansa e a cota acaba. `/health` checa o Postgres.
- E-mail em produção: o Render gratuito bloqueia SMTP, então com `Email:PeloSite=true` a Api chama `POST /api/interno/email` do site (`TransportePeloSite`), protegido por `SEGREDO_DO_FRONT`, e o site envia pelo Gmail. Nunca registre o corpo nem afrouxe a checagem do segredo.
- Consulta à Caixa (`Bolao.Infra/Resultados`): endpoint público não documentado; concurso sem sorteio vem como HTTP 500 com um 404 dentro. `ConsultaComMemoria` guarda cada resposta por 5 minutos. Com `Resultados:PeloSite=true` ela sai por `GET /api/interno/resultado/{concurso}` do site, que roda em São Paulo (`gru1` no `web/vercel.json`), porque a Caixa pode recusar servidor estrangeiro. Chamadas da Api ao site usam `ConexaoComOSite`; no site, `pedidoDaApi`. Se a Caixa recusar, vale a reserva ou a digitação: não disfarce nem contorne o bloqueio.
- A connection string aceita o formato `postgresql://` (`ConexaoPostgres.Normalizar`); `sslmode=require` vira `VerifyFull`.
- Configuração obrigatória nova da Api entra também no `render.yaml`; do front, em `web/.env.example` e `docs/publicar.md`.
- Mudou o que o app guarda ou por onde os dados passam? Atualize `web/app/privacidade/page.tsx` e a data.

## Front (web/)

- **Next.js 16** (App Router, Turbopack, React 19, Tailwind 4). Essa versão muda APIs em relação ao que se costuma lembrar: leia `web/node_modules/next/dist/docs/` antes de usar algo novo (ver `web/AGENTS.md`). `middleware.ts` agora é `proxy.ts`; `params` e `cookies()` são assíncronos; `cacheComponents: true` exige que acesso dinâmico fique dentro de `<Suspense>` (os layouts já envolvem as páginas).
- **BFF, token nunca no JavaScript:** o login passa por `POST /api/sessao`, que guarda o JWT no cookie httpOnly `bolao_sessao` (SameSite=Lax, Secure em produção, expira junto com o token). Todo o resto vai por `app/api/[...caminho]/route.ts`, que repassa para `API_URL` com `Authorization: Bearer`. O proxy bloqueia `auth/login` direto e recusa métodos de escrita com `Origin` de outro host (CSRF). `proxy.ts` manda quem não tem cookie para `/entrar?voltar=...`; o `voltar` só aceita caminho do próprio site, sempre por `destinoSeguro` (`lib/destino.ts`).
- **CSP** em `lib/csp.ts`: a página só carrega e só envia dados para o próprio site. Serviço externo chamado pelo navegador (script, fonte, imagem, fetch) precisa entrar lá, e antes pense se não dá para passar pelo proxy. Resposta do proxy sai sempre com `no-store`.
- **Páginas:** `page.tsx` é um shell de servidor (só `metadata`) que renderiza um componente cliente. Dados vêm do SWR via `useApi("pools")` (caminho da Api sem `/api`); escrita via `api(caminho, metodo, corpo)` de `lib/api.ts`, que lança `ErroDaApi` (`codigo`, `campo(nome)`, `errosDeJogo`) e, em 401, volta para o login. Formulários usam `useEnvio()` para carregando/erro e `<Formulario erro={erro}>` no lugar de `<form>`, que leva até o campo recusado.
- **Rede ruim não apaga a tela:** com dados carregados, use `erroQueImpede(error, data)` para decidir o `ErroAoCarregar` e mostre `<SemAtualizar>`; trocar a tela por qualquer `error` perde o que a pessoa está preenchendo. Quando "ainda não existe" é resposta normal (resultado, prêmio), use `useApiOuNada`, que devolve `null`.
- Ação que muda algo importante pede confirmação com `Confirmacao` (diálogo próprio; `perigo` quando apaga), nunca `window.confirm`. Janela com conteúdo próprio usa a moldura `Dialogo`.
- Rotas do front em português (`/` lista os bolões, `/buscar`, `/boloes/novo`, `/boloes/[id]`, `/boloes/[id]/jogos`, `/convite/[codigo]`, `/conta`); `/privacidade` e `/ajuda` (Como funciona) são abertas a todos; `(publico)` = telas sem login, `(app)` = com login. Os links dos e-mails da Api (`/confirmar-email`, `/redefinir-senha`, `/convite/{codigo}`) apontam para essas rotas (`App:UrlDoFront`).
- **Regras ficam na Api.** O front só faz o que melhora a digitação (cartela 01–60, completar aleatório, contar dezenas) e mostra os erros da Api traduzidos em `lib/erros.ts` (`ErroDeJogo` → mensagem). Não recalcule preço, rateio ou conferência no front; `lib/combinatoria.ts` serve só para mostrar quantas apostas simples um jogo vale. Preço da aposta nunca é constante no front.
- Campo de senha é sempre `CampoDeSenha` (botão de mostrar). Criar senha (cadastro e redefinição) usa sempre `CamposDeSenha`, que pede a senha duas vezes; a conferência é só do front. Criar e editar bolão usam o mesmo `FormularioDeBolao`.
- Arquivo vai em `FormData` por `api()` (que não põe content-type). Quem não pagou aparece com o carimbo vermelho "Caloteiro" (`Carimbo tom="vermelho"`).
- Datas mostradas no fuso `America/Sao_Paulo` e dinheiro em BRL (`lib/formatos.ts`). Valor em reais digitado usa sempre `CampoMoeda` (máscara pelos centavos, `digitarMoeda`).
- **Vídeo de Como funciona:** `public/videos/como-funciona.mp4` (720p, ~4 MB, com capa `.jpg`), fora do `proxy.ts` para quem não tem conta. Aparece em `/ajuda` (link no menu da conta e embaixo do login) e no cartão `BoasVindas` do início, que some depois de aberto ou dispensado (`localStorage`). O projeto que gera o vídeo fica fora do repositório.
- PWA: `app/manifest.ts`, ícones gerados com `ImageResponse` (`app/icon.tsx`, `app/apple-icon.tsx`, `app/icones/[tamanho]`). Ainda sem service worker/offline.
- **Navegação do bolão:** no celular as seções ficam numa barra fixa embaixo (`CabecalhoDoBolao`); a partir de `sm`, no topo. O que gruda ou fica fixo embaixo usa `--rodape` (altura da barra + área segura), nunca `bottom-0`. O `SeletorDeDezenas` tem a própria barra com contador e `acao`. Conteúdo secundário vai em `CartaoRecolhivel`.
- UI própria em `components/ui.tsx` (sem biblioteca de componentes), mobile first. Alvos de toque ≥ 44px (`min-h-11`).
- **Visual "bilhete de loteria":** papel claro por padrão; modo escuro por classe `.dark` no `<html>` (`@custom-variant dark`), escolhido no botão `AlternarTema` e guardado em `localStorage` (`lib/tema.ts`; o script no `<head>` aplica antes de pintar). Cores só pelos tokens de `globals.css` (`fundo`, `superficie`, `superficie-2`, `texto`, `suave`, `borda`, `marca-*`, `ouro-*`), nunca cinza/branco fixo. `contorno` é para o que se preenche ou marca (3:1); texto tem no mínimo 12px (`text-xs`) e 4,5:1, então nada de opacidade em texto. Campo e `<select>` com `text-base` (menos que 16px dá zoom no iPhone). `globals.css` tira a aparência nativa da lista e, no iPhone, da data, porque o Safari ignora a altura e a largura delas. Fontes: Bricolage Grotesque (títulos/números) e Instrument Sans (texto).
- Dezenas sempre como bola 3D (`.bola`, `.bola-verde`, `.bola-ouro`, `.bola-apagada`; componente `Bola`/`Dezenas`). Cartões de bolão usam `.bilhete` + `.sombra-bilhete` (recortes laterais) e `.picote`.
- Animações em CSS (`.surgir` com `--i` para escalonar, `.estalo`, `.sorteio`, `.flutuar`, `.esqueleto`), contadores com `useContagem`; efeitos em `components/efeitos.tsx` (`Inclinavel`, `Chuva`, `Carimbo`, `ContagemRegressiva`); tudo respeita `prefers-reduced-motion`. Componente cliente que usa `usePathname`/`useParams` em layout fica dentro de `<Suspense>` (senão o Next acusa "Blocking Route").
- Testes do front em `web/tests/*.test.ts` (Vitest) para o que está em `lib/`; nome do teste em português como no backend. `npm run lint` sem avisos e `npm run build` passando antes de concluir.

## Questões em aberto (não decidir sozinho)

- Nenhuma no momento.
