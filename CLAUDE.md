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
- **Jogo repetido é bloqueado dentro do bolão (dez/2026):** o escopo dizia "gera aviso"; agora é erro (`ErroDeJogo.JogoRepetidoNoBolao`) e o banco garante com índice único `(BolaoId, Chave)`. A checagem é só dentro de cada bolão: outro bolão do mesmo grupo e outros grupos podem ter o mesmo jogo, então repetir números em concursos futuros e importar jogos continuam funcionando.

## Estrutura

```
Bolao.sln
src/Bolao.Domain   regras de negócio puras (sem EF, sem ASP.NET, sem I/O)
src/Bolao.Infra    EF Core + PostgreSQL, integrações externas (resultado da Caixa, storage)
src/Bolao.Api      ASP.NET Core (REST + JWT) e worker (BackgroundService)
tests/Bolao.Tests        xUnit do domínio (rápidos, sem I/O)
tests/Bolao.Infra.Tests  integração com Postgres real via Testcontainers (precisa do Docker rodando)
docker-compose.yml Postgres local (db/usuário `bolao`, senha `bolao_dev`, porta 5432)
```

Dependências: `Api → Infra → Domain`; `Api → Domain`. **Domain não referencia nada.** O front (Next.js PWA) ainda não existe.

## Comandos

```powershell
docker compose up -d --wait   # Postgres
dotnet tool restore            # dotnet-ef local (dotnet-tools.json)
dotnet ef database update --project src/Bolao.Infra
dotnet build
dotnet test                    # domínio + integração (Docker obrigatório)
dotnet test tests/Bolao.Tests  # só domínio
dotnet run --project src/Bolao.Api   # GET /health checa o Postgres
```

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
- Jogo repetido no mesmo bolão é **erro** (ver decisões acima). A chave é dezenas ordenadas com dois dígitos e hífen (`04-08-15-16-23-42`), gerada por `ChaveDoJogo.Gerar`.
- Prazo: jogo pode ser criado/alterado somente se `agora < prazo`.
- Records imutáveis para resultados; classes estáticas para cálculos sem estado. Mantenha um arquivo por conceito, agrupado por pasta (`Comum`, `Grupos`, `Boloes`, `Participacoes`, `Jogos`, `Conferencia`, `Resultados`, `Comprovantes`, `Loterias`, `Pagamentos`, `Rateio`).
- **Entidades:** herdam de `Entidade`; setters privados, construtor privado sem parâmetros para o EF e construtor/fábrica pública que valida invariantes. Mudanças de estado por métodos (`MarcarPago`, `InformarPremio`). Nenhum atributo de EF no domínio: todo mapeamento fica em `Bolao.Infra/Persistencia/Configuracoes`.
- A entidade do bolão se chama `BolaoDoGrupo`, porque `Bolao` colide com o namespace raiz. Não crie tipos chamados `Bolao`.
- Entidades referenciam o usuário só por `Guid` (`UsuarioId`, `DonoId`...). O `Usuario` do Identity vive na Infra.

## Testes

- Toda regra de negócio nova vem com testes em `tests/Bolao.Tests`, espelhando a pasta do domínio (`Jogos/ValidadorDeJogoTests.cs`).
- Mapeamento, constraint ou consulta nova vem com teste em `tests/Bolao.Infra.Tests` contra o Postgres do Testcontainers (nunca SQLite nem InMemory). Use `Cenario.CriarAsync` e Ids novos por teste; não há limpeza entre testes.
- Datas de teste são fixas (`Cenario.Agora`), nunca `DateTimeOffset.Now`.
- Nome do teste em português descrevendo o comportamento: `Dezena_repetida_e_erro`.
- Use os exemplos do escopo como casos de teste (tabela de preços, jogo de 8 dezenas com 6 acertos = 1 sena, 12 quinas, 15 quadras).
- Valores `decimal` em `[InlineData]` vão como string e são lidos com `CultureInfo.InvariantCulture`.
- `dotnet test` precisa passar sem avisos antes de considerar uma tarefa concluída.

## Banco

- PostgreSQL 17 via EF Core 9 + Npgsql; ASP.NET Core Identity (`IdentityDbContext<Usuario, IdentityRole<Guid>, Guid>`). Registro em `AddInfra(configuration)`.
- **Nomes em snake_case** (`EFCore.NamingConventions`), inclusive as tabelas do Identity (`usuarios`, `usuario_tokens`...). Check constraints são SQL cru: escreva os nomes de coluna em snake_case.
- Ids gerados no domínio (`ValueGeneratedNever`): para inserir, `Add` explícito ou adicionar à coleção de um agregado carregado.
- `DateTimeOffset` → `timestamptz`, sempre gravado em UTC (conversor global no `BolaoDbContext`); ao ler, o offset é zero.
- Dinheiro `numeric(12,2)`; preço da aposta simples `numeric(10,2)`. Enums gravados como texto.
- `Dezenas` como `integer[]` (consultas por elemento funcionam: `j.Dezenas.Contains(42)`).
- Jogo guarda `BolaoId` desnormalizado, com FK composta `(participacao_id, bolao_id)` para a participação, garantindo que é o mesmo bolão dela. `(BolaoId, Numero)` e `(BolaoId, Chave)` são únicos. O validador acusa o repetido antes; o índice cobre cadastros simultâneos (tratar `DbUpdateException` de violação única como `JogoRepetidoNoBolao`).
- E-mail único também no banco (`ix_usuarios_normalized_email`), além da regra do Identity.
- Resultado é por concurso (`(Loteria, Concurso)` único), compartilhado entre bolões do mesmo concurso.
- `precos_da_aposta` vem carregada com R$ 6,00 (Mega-Sena e Mega da Virada) pela migration inicial. Reajustes são atualização de dado, não migration nova.
- Exclusões: filhos de agregado em cascata (membros, convites, participações, jogos, comprovantes); referências a usuário e grupo→bolão são `Restrict`.
- Connection string de desenvolvimento em `src/Bolao.Api/appsettings.Development.json` (`ConnectionStrings:Bolao`). Segredos de produção nunca no repositório.

## Questões em aberto (não decidir sozinho)

- Bolão com jogos de tamanhos diferentes ou um tamanho só (hoje: um só, `dezenasPorJogo` do bolão)?
