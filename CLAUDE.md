# Bolão Mega

App para organizar bolões da Mega-Sena entre amigos: grupos, bolões, jogos, conferência e rateio.
Escopo completo do MVP: [docs/App de Bolão Mega — Escopo do MVP.md](docs/App%20de%20Bolão%20Mega%20—%20Escopo%20do%20MVP.md).
Leia o escopo antes de implementar qualquer regra de negócio; em caso de conflito, o escopo vence e a divergência deve ser apontada.

## Princípios do produto (não negociáveis)

- O app **não guarda dinheiro**: Pix vai direto para o organizador; o app só registra quem pagou.
- O app **não registra apostas**: guarda apenas foto/PDF do bilhete.
- Nada de cobrar porcentagem sobre arrecadação ou prêmio.

## Decisões que divergem do escopo

- **Valor único por pessoa (dez/2026):** por ora todo participante paga o mesmo valor (ex.: R$ 50,00) e não há cotas múltiplas nem fracionadas. Arrecadado = valor por pessoa × pagantes (`Arrecadacao.Total`); rateio = total ÷ pagantes, igual para todos. Onde o escopo fala em "cota" e "número máximo de cotas por pessoa", leia "participação" com valor fixo. Se cotas voltarem, o rateio passa a ser proporcional às cotas.

## Estrutura

```
Bolao.sln
src/Bolao.Domain   regras de negócio puras (sem EF, sem ASP.NET, sem I/O)
src/Bolao.Infra    EF Core + PostgreSQL, integrações externas (resultado da Caixa, storage)
src/Bolao.Api      ASP.NET Core (REST + JWT) e worker (BackgroundService)
tests/Bolao.Tests  xUnit
docker-compose.yml Postgres local (db/usuário `bolao`, senha `bolao_dev`, porta 5432)
```

Dependências: `Api → Infra → Domain`; `Api → Domain`. **Domain não referencia nada.** O front (Next.js PWA) ainda não existe.

## Comandos

```powershell
docker compose up -d --wait   # Postgres
dotnet build
dotnet test
dotnet run --project src/Bolao.Api
```

Alvo é `net9.0` (definido em `Directory.Build.props`, junto com `Nullable`, `ImplicitUsings` e `TreatWarningsAsErrors`). A máquina atual só tem SDK 8 e 10; o SDK 10 compila `net9.0` e os testes rodam no runtime 9.

## Convenções de código

- **Idioma:** domínio em português, usando os termos do escopo (Jogo, Dezenas, Bolão, Participação, Arrecadação, Rateio, Sena/Quina/Quadra, Chave). Sem acentos em identificadores. Rotas da API em inglês, como na tabela do escopo (`/pools/{id}/games`).
- **Domínio puro e determinístico:** nada de `DateTime.Now`, `Guid.NewGuid()` em regra, I/O ou configuração dentro de `Bolao.Domain`. Hora atual e preço da aposta simples entram como parâmetro.
- **Preço da aposta simples nunca é constante no código**: vem de configuração por loteria (a Caixa reajusta). O domínio só sabe calcular `C(n,6) × preço`.
- **Dinheiro é `decimal`**, sempre em centavos exatos. No rateio a parte de cada pessoa é **truncada** no centavo (`Dinheiro.TruncarNoCentavo`) e a diferença vira `Sobra`, nunca arredondada para cima.
- **Combinatória é inteira e exata** (`Combinatoria.Combinacoes`, `long`, `checked`); nunca use `double` para C(n,k).
- **Erros esperados vs. exceções:**
  - Entrada de usuário que pode falhar normalmente (validação de jogo) → resultado com lista de erros/avisos (`ValidacaoDeJogo`), sem exceção.
  - Violação de regra de negócio que impede a operação (resultado inválido, rateio sem pagantes) → `RegraDeNegocioException`.
  - Erro de programação/configuração (modalidade fora de 6–20, preço ≤ 0) → `ArgumentException`/`ArgumentOutOfRangeException`.
- Jogo repetido no bolão é **aviso**, não erro. A chave é dezenas ordenadas com dois dígitos e hífen (`04-08-15-16-23-42`), gerada por `ChaveDoJogo.Gerar`.
- Prazo: jogo pode ser criado/alterado somente se `agora < prazo`.
- Records imutáveis para resultados; classes estáticas para cálculos sem estado. Mantenha um arquivo por conceito, agrupado por pasta (`Comum`, `Jogos`, `Conferencia`, `Pagamentos`, `Rateio`).

## Testes

- Toda regra de negócio nova vem com testes em `tests/Bolao.Tests`, espelhando a pasta do domínio (`Jogos/ValidadorDeJogoTests.cs`).
- Nome do teste em português descrevendo o comportamento: `Dezena_repetida_e_erro`.
- Use os exemplos do escopo como casos de teste (tabela de preços, jogo de 8 dezenas com 6 acertos = 1 sena, 12 quinas, 15 quadras).
- Valores `decimal` em `[InlineData]` vão como string e são lidos com `CultureInfo.InvariantCulture`.
- `dotnet test` precisa passar sem avisos antes de considerar uma tarefa concluída.

## Banco (quando a Infra for implementada)

- PostgreSQL via EF Core (Npgsql). `Dezenas` como `smallint[]`.
- Jogo guarda `BolaoId` desnormalizado, com índice único `(BolaoId, Chave)`.
- Resultado é por concurso, compartilhado entre bolões do mesmo concurso.
- Connection string de desenvolvimento em `src/Bolao.Api/appsettings.Development.json` (`ConnectionStrings:Bolao`). Segredos de produção nunca no repositório.

## Questões em aberto (não decidir sozinho)

- Bolão com jogos de tamanhos diferentes ou um tamanho só (hoje: um só, `dezenasPorJogo` do bolão)?
