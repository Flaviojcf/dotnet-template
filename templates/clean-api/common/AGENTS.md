# AGENTS.md — Arquitetura e desenvolvimento backend .NET

Diretrizes para agentes de desenvolvimento e para revisão de PRs em APIs .NET com
Clean Architecture. Valem para qualquer projeto criado a partir do template; os
exemplos usam a feature `Items`, que o template gera como ponto de partida.

**MUST** indica regra obrigatória. **Exceção** indica o único desvio permitido. Os
exemplos completos ficam em [`docs/architecture/`](docs/architecture/); leia o
arquivo da camada antes de alterá-la:

| Camada         | Exemplos                                                             |
| -------------- | -------------------------------------------------------------------- |
| Domain         | [domain.md](docs/architecture/domain.md)                             |
| Application    | [application.md](docs/architecture/application.md)                   |
| Infrastructure | [infrastructure.md](docs/architecture/infrastructure.md)             |
| WebApi         | [webapi.md](docs/architecture/webapi.md)                             |
| Testes         | [testing.md](docs/architecture/testing.md)                           |
| Logs           | [logging.md](docs/architecture/logging.md)                           |
| Estilo         | [code-style.md](docs/architecture/code-style.md)                     |
| Configuração   | [configuration.md](docs/configuration.md)                            |

## 1. Dependências entre camadas

```text
WebApi ───────────────► Application ───► Domain
   │                         ▲             ▲
   │ (só composição de DI)   │ implementa  │ implementa
   └──────► Infrastructure.* ┴─────────────┘
```

- **MUST** Domain não referencia nenhuma outra camada nem frameworks de infraestrutura (EF, ASP.NET, SDKs).
- **MUST** Application referencia apenas Domain (e pacotes como FluentValidation e `Microsoft.Extensions.Logging.Abstractions`).
- **MUST** Infrastructure implementa contratos de Domain e Application; projetos `Infrastructure.*` não se referenciam entre si.
- **MUST** WebApi depende da Application e referencia Infrastructure somente para compor a DI.
- **MUST** Interfaces ficam na camada interna que precisa da capacidade; implementações de banco, protocolos e SDKs ficam na Infrastructure.
- **MUST** Controllers não acessam repositórios, `DbContext` nem SDKs — só interfaces de use case.
- **MUST** Contratos internos não expõem `IFormFile`, `HttpContext`, `IActionResult`, `DbSet`, `IQueryable` ou tipos de SDK.
- **MUST NOT** criar projetos, abstrações ou pontos de extensão sem necessidade concreta.

## 2. Injeção de dependência

Cada projeto executável e cada `Infrastructure.*` tem `DependencyInjection/DependencyInjection.cs`
com um método de extensão que registra **somente** os próprios serviços. O `Program.cs`
encadeia esses métodos e configura o host.

- Domain não tem DependencyInjection. Projetos só de contratos/mensagens também não.
- Workers criam um escopo por execução (`IServiceScopeFactory`) para resolver serviços Scoped.
- Singletons nunca capturam dependências Scoped.

| Serviço                                    | Lifetime                         |
| ------------------------------------------ | -------------------------------- |
| Use cases                                  | Scoped                           |
| Repositórios, Unit of Work, `DbContext`    | Scoped                           |
| Validators                                 | Transient                        |
| Serviços sem estado e seguros p/ concorrência | Singleton, quando adequado   |
| Clientes HTTP                              | Refit via `AddRefitClient` (HttpClientFactory) |

## 3. Domain

```text
Domain/
├── Abstractions/        # IUnitOfWork (e BaseEntity/IDomainEvent, se usados) — nada mais
├── Items/
│   ├── Item.cs
│   ├── ItemErrors.cs
│   └── IItemRepository.cs
├── Shared/              # enums/value objects usados por mais de uma entidade
└── Results/
    ├── Result.cs        # Result e Result<T>
    ├── Error.cs
    └── ErrorType.cs
```

- **MUST** Um tipo por arquivo; entidade, repositório, enums e value objects exclusivos ficam na pasta da entidade.
- **MUST** Entidades protegem invariantes: construtor privado, fábrica `Create` que retorna `Result<T>`, setters privados, transições por métodos de negócio.
- **MUST** Um repositório por entidade ou agregado, com métodos específicos (`GetByIdAsync`, `ExistsByEmailAsync`, `ListAsync(filter)`), nunca genéricos que vazem persistência.
- **MUST NOT** expor `IQueryable`, `DbSet`, tipos do EF ou Requests/Responses da Application em contratos do Domain.
- **MUST NOT** transformar `Shared` em pasta de utilitários, nem criar eventos ou value objects só para "completar" a estrutura.
- Domain não registra logs; quem chama registra o resultado.

## 4. Application

```text
Application/
├── DependencyInjection/DependencyInjection.cs
└── UseCases/
    ├── Items/
    │   ├── CreateItem/
    │   │   ├── CreateItemRequest.cs
    │   │   ├── CreateItemResponse.cs
    │   │   ├── CreateItemRequestValidator.cs
    │   │   ├── ICreateItemUseCase.cs
    │   │   ├── CreateItemUseCase.cs
    │   │   ├── CreateItemUseCaseLogs.cs
    │   │   └── ItemCreatedMessage.cs   # evento publicado pela ação
    │   └── GetItemById/
    └── Access/            # feature por responsabilidade, sem entidade própria
        ├── IPasswordHasher.cs   # contrato externo na feature que o consome
        └── SignIn/
```

- **MUST** Uma pasta por ação, com Request, Response, RequestValidator (FluentValidation), interface `I<Ação>UseCase` e implementação `<Ação>UseCase`.
- **MUST** O use case expõe um único método público `Task<Result<TResponse>> ExecuteAsync(TRequest request, CancellationToken cancellationToken)`.
- **MUST** O use case executa o próprio validator antes de qualquer operação.
- **MUST** Falhas previstas retornam `Result`/`Result<T>` com `Error` tipado; exceções ficam para falhas inesperadas.
- **MUST** O controller chama a interface do use case diretamente. **Não usar MediatR** nem `ICommand`/`IQuery`/handlers; o template já não gera essas abstrações.
- **MUST NOT** agrupar várias ações numa classe (`ItemUseCases` com `CreateAsync`, `DeleteAsync`...).
- FluentValidation protege a **entrada**; invariantes continuam no Domain.
- Contratos de serviços externos (`IPasswordHasher`, `IFileStorage`, `IPaymentGateway`) ficam na feature consumidora da Application.
- Processamento em background: a lógica é um use case na feature responsável; o worker da WebApi só hospeda e agenda a execução.

**Exceções**
- Ação sem entrada: não criar Request vazio nem validator sem regras.
- Parâmetros de rota e query são entrada — compõem o Request (`new GetItemByIdRequest(id)`).
- Operação sem conteúdo retorna `Result` (sem valor), convertido em HTTP 204.
- Download retorna um contrato de conteúdo independente de HTTP (`FileContent(Stream Content, string ContentType, string FileName)`), adaptado pela WebApi.

## 5. Infrastructure

Um `.csproj` por contexto externo, criado só quando necessário:
`Infrastructure.<Banco>`, `Infrastructure.Auth`, `Infrastructure.FileSystem`,
`Infrastructure.<ServiçoExterno>`.

```text
Infrastructure.<Banco>/
├── DependencyInjection/DependencyInjection.cs
└── Persistence/
    ├── Items/
    │   ├── ItemConfiguration.cs
    │   ├── ItemRepository.cs
    │   └── ItemRepositoryLogs.cs
    ├── Migrations/
    └── ApplicationDbContext.cs
```

- **MUST** Organização interna por feature; configurações, SDKs e opções de uma integração ficam no projeto dela.
- **MUST NOT** reunir integrações de contextos diferentes num projeto genérico só porque todas usam HTTP.
- **MUST** Bancos relacionais: um `IEntityTypeConfiguration<T>` e um repositório **por entidade persistida**; a configuração concentra mapeamentos, índices, relacionamentos e restrições daquela entidade.
- **MUST NOT** criar um arquivo único com mapeamentos ou repositórios de todas as entidades.
- **MUST** Filtro, ordenação e paginação executados no banco — nunca carregar a coleção para paginar em memória.
- **MUST** Chamadas HTTP a outros serviços usam **Refit**: uma interface Refit (`I<Serviço>Api`, `internal`) descreve os endpoints e um adaptador (`<Serviço>Client`) implementa o contrato da Application, traduzindo DTOs externos, status e `ApiException` em `Result`. A interface Refit e seus DTOs nunca saem do projeto `Infrastructure.*`.
- Migrations ficam no projeto do respectivo banco.
- Protocolo, serialização externa, retentativas e erros específicos do provedor ficam isolados na implementação.

## 6. WebApi

Cada action faz três coisas: **adapta a entrada HTTP → chama a interface do use case → converte o resultado em HTTP**.

- **MUST** Sem regra de negócio nem acesso a persistência no controller.
- **MUST** Conversão de `Error` para status code centralizada (`ErrorExtensions.ToActionResult`) com envelope `ApiResponse<T>` consistente.
- **MUST** Autenticação, autorização HTTP, cookies, CSRF, CORS e serialização ficam na borda.
- **MUST** Autorização sobre **recursos** (ex.: "só o dono altera") também é garantida no use case.
- **MUST** Middleware global trata exceções inesperadas sem expor detalhes internos.
- **MUST** Cada action declara a interface do **seu** use case como parâmetro `[FromServices]`; use cases não são injetados no construtor do controller. O construtor recebe só dependências comuns a todas as actions (ex.: `ILogger<T>`).
- **MUST** Todo parâmetro de action declara a origem explicitamente: `[FromRoute]`, `[FromQuery]`, `[FromHeader]`, `[FromForm]`, `[FromBody]` ou `[FromServices]`; nada depende da inferência do `[ApiController]`. Única exceção: `CancellationToken`. Quando o Request do use case junta corpo com rota ou header, o corpo usa um modelo HTTP próprio (`<Ação>Body`) na pasta do controller, e a action monta o Request.
- **MUST** Uma interface de use case por action; propagar o `CancellationToken` da action.

## 7. Logs estruturados

- **MUST** Logs em classes `[ExcludeFromCodeCoverage] internal static partial class <Classe>Logs` com métodos de extensão `[LoggerMessage(LogLevel.<Nível>, "<Mensagem>.")]` sobre `ILogger`, no mesmo diretório da classe que loga (controller, use case, implementação de infraestrutura). Nunca `logger.LogInformation(...)` direto: `CA1848` é erro no build.
- **MUST** Eventos de início, sucesso, rejeição e falha conforme a operação; rejeição sempre com `ErrorCode` e `Reason`.
- **MUST** Templates constantes com propriedades estruturadas (`{ItemId}`), nunca interpolação.
- **MUST** Contexto útil: `Action`, identificadores, `ErrorCode`, `Reason`, duração, tentativas. Infraestrutura registra operação externa, resultado e contexto técnico.
- **MUST** `EventId` estável e único dentro de cada classe de logs: não informe o número; o gerador deriva o valor do nome do método.
- **MUST** A exceção completa é registrada uma vez, no ponto que a trata — não repetir a stack trace por camada.
- **MUST NOT** registrar senhas, tokens, cookies, credenciais, corpos completos ou dados pessoais desnecessários.
- **MUST** Mesmo `TraceId` em todo o fluxo. Os logs do controller o registram explicitamente (`Activity.Current?.TraceId`); use cases e infraestrutura herdam pelo `Activity`/escopo de log (OpenTelemetry), sem receber `traceId` como parâmetro.
- **MUST** Processamento em background guarda o `TraceId` de origem (ex.: na tarefa enfileirada) e o restaura ao executar.

## 8. Estilo de código

- **MUST** Métodos com corpo em bloco; evitar `=>` em métodos, propriedades e funções locais (ver §11 sobre o `.editorconfig`).
- Lambdas só onde a API exige (LINQ, FluentValidation, DI) e curtas; lógica extensa vai para método nomeado.
- **MUST** Linha em branco entre membros (antes dos atributos do próximo método) e entre **cada instrução** do método. A regra FJC0001 (analyzer `CodeStyle.Analyzers`) quebra o build quando falta; o code fix do analyzer, na IDE, corrige em lote.
- **MUST** `if` explícito para separar falha e sucesso; nada de ternário misturando erro e retorno de sucesso.
- **MUST** Chaves em todo bloco condicional.
- **MUST** Nomes completos: `cancellationToken`, `request`, `donor` — nunca `ct`, `req`, `d`.

## 9. Testes

| Projeto          | Escopo                                                                 | Infra                         |
| ---------------- | ---------------------------------------------------------------------- | ----------------------------- |
| UnitTests        | Invariantes, validators, use cases, comportamento isolável de infra    | Nenhum banco/container/rede   |
| IntegratedTests  | Um endpoint por vez: validação, autorização, persistência, contrato HTTP | Banco real em Testcontainers + migrations |
| FunctionalTests  | Jornadas de negócio em Gherkin pt-BR (Dado/Quando/Então)               | HTTP + Testcontainers         |

- **MUST** Nome `Given_<Contexto>_When_<Ação>_Then_<Resultado>`; corpo em Arrange / Act / Assert.
- **MUST** UnitTests espelham camada e feature: `Domain/Items/`, `Application/UseCases/Items/CreateItem/`, `Infrastructure/<Banco>/Items/`, `WebApi/`.
- **MUST** IntegratedTests organizados por controller e endpoint; dados isolados por execução.
- **MUST** FunctionalTests organizados por jornada: `<Jornada>/Features/*.feature` e `<Jornada>/Steps/*.cs`; uma jornada pode passar por vários controllers.
- Serviços externos que exigem credenciais ou internet são substituídos por implementações controladas na fronteira (Infrastructure), nunca no use case.

## 10. Git e execução local

- **MUST** Branch dedicada antes de alterar código, com um dos prefixos aceitos pelo `branch-name-check` (`feat/`, `feature/`, `fix/`, `bugfix/`, `hotfix/`, `release/`, `chore/`, `docs/`, `refactor/`, `test/`); nunca trabalhar na `main`.
- **MUST** Conventional Commits (`feat`, `fix`, `docs`, `test`, `refactor`, `chore`, `hotfix`).
- **MUST** Docker, Compose e testes com containers rodam no WSL; não depender do Docker Desktop salvo pedido explícito.
- **MUST** Respeitar os checks do repositório (`dotnet build` com warnings como erro, `dotnet format`, testes, cobertura).

## 11. Conflitos conhecidos

Pendências a resolver na refatoração; até lá, siga a regra deste documento sempre que o build permitir.

- **`.editorconfig` × §8:** métodos, construtores e funções locais já exigem corpo em bloco como **erro** de build (`IDE0022`, `IDE0021` e `IDE0061`, com `TreatWarningsAsErrors` e `EnforceCodeStyleInBuild`). Propriedades, acessores, indexadores e operadores ainda exigem `=>` como erro (`csharp_style_expression_bodied_* = true:error`); até o `.editorconfig` mudar, siga-o nesses membros. Lambdas não são verificadas (`IDE0053` desligado): mantenha-as curtas, conforme a §8.
- **Persistência do template:** os providers de banco ainda geram `Persistence/Configurations/` e `Persistence/Repositories/` separadas por tipo. Este documento prevalece: `Persistence/<Entidade>/`. Projetos anteriores também podem ter `ICommand`/`IQueryHandler` e `*QueryHandler`; use `UseCases/<Feature>/<Ação>/` com `ExecuteAsync`.

## 12. Checklist de implementação e revisão de PR

- [ ] Nenhuma referência proibida entre camadas; controller só conhece interfaces de use case, recebidas por action via `[FromServices]`; todo parâmetro com origem explícita (`[FromRoute]`, `[FromQuery]`, `[FromHeader]`...).
- [ ] Cada ação tem pasta própria com Request, Response, Validator (se houver regras), interface, use case e logs.
- [ ] Use case valida a entrada, retorna `Result` para falhas previstas e propaga `cancellationToken`.
- [ ] Entidades com fábrica validada e estado protegido; um repositório por entidade, sem `IQueryable`.
- [ ] Um `IEntityTypeConfiguration` e um repositório por entidade; filtro e paginação no banco.
- [ ] Integrações externas no próprio `Infrastructure.*`, registradas no próprio `DependencyInjection.cs`.
- [ ] Lifetimes corretos; worker cria escopo por execução.
- [ ] Logs `[LoggerMessage]` com rejeição detalhada e sem dados sensíveis.
- [ ] Estilo: blocos explícitos, `if` para falha/sucesso, linhas em branco, nomes completos.
- [ ] Testes unitários, integrados e funcionais nos lugares e nomes definidos; build, format e testes verdes.
