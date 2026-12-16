# AGENTS.md — Web API .NET com Vertical Slice Architecture

Diretrizes para agentes de desenvolvimento e para revisão de PRs deste serviço. O código é
organizado por **fatias verticais** (uma pasta por funcionalidade, com tudo o que ela precisa),
não por camadas técnicas. O exemplo gerado pelo template é a fatia
`Features/Campaigns/CheckEligibility`, que consulta uma API externa de campanhas.

**MUST** indica regra obrigatória. **Exceção** indica o único desvio permitido. Os exemplos
completos ficam em [`docs/`](docs/index.md); leia o arquivo do assunto antes de alterá-lo:

| Assunto                | Exemplos                                                  |
| ---------------------- | --------------------------------------------------------- |
| Fatias e projetos      | [slices.md](docs/architecture/slices.md)                  |
| Logs estruturados      | [logging.md](docs/architecture/logging.md)                |
| Configuração e segredos| [configuration.md](docs/architecture/configuration.md)    |
| Testes                 | [testing.md](docs/architecture/testing.md)                |

## 1. Projetos e dependências

```text
WebApi ───► Application
   │            └── Features/<Contexto>/<Ação>/   (use case, contratos, cliente externo, settings, DI)
   └── Controllers, middlewares, auth HTTP, Program.cs
CodeStyle.Analyzers ─► analyzer da casa (FJC0001), ligado a todos os projetos pelo Directory.Build.props
```

- **MUST** `Application` não referencia ASP.NET Core (`HttpContext`, `IActionResult`, `IFormFile`); o que vem da borda chega por abstrações (ex.: `ICurrentBearerTokenAccessor`).
- **MUST** `WebApi` só adapta HTTP: chama a interface do use case e converte o `Result` em resposta.
- **MUST** Cada fatia registra os próprios serviços num `DependencyInjection.cs` dentro da pasta da fatia; o `DependencyInjection` raiz da Application só encadeia as fatias.
- **MUST NOT** criar projetos, camadas ou abstrações genéricas (repositório genérico, MediatR, `ICommand`) sem necessidade concreta.

## 2. Fatia vertical

```text
Application/Features/Campaigns/CheckEligibility/
├── Contracts/                 # Request e Response do use case
├── Downstream/                # interface Refit, DTO externo e cliente que traduz erros em Result
├── Errors/                    # erros tipados da fatia
├── Settings/                  # options da fatia, validadas na inicialização
├── Auth/                      # handler que repassa o token do usuário (quando há auth)
├── ICheckCampaignEligibilityUseCase.cs
├── CheckCampaignEligibilityUseCase.cs
├── CheckCampaignEligibilityUseCaseLogs.cs
└── DependencyInjection.cs
```

- **MUST** Um use case por ação, com um único método público `Task<Result<TResponse>> ExecuteAsync(TRequest request, CancellationToken cancellationToken)`.
- **MUST** O use case valida a entrada antes de chamar qualquer dependência e devolve `Error.Validation` para entrada inválida.
- **MUST** Falhas previstas retornam `Result`/`Error` tipado; exceções ficam para falhas inesperadas.
- **MUST** Chamadas HTTP a outros serviços usam **Refit** + Polly; o cliente (`<Serviço>Client`) traduz `ApiException`, timeouts e cancelamento em `Result`.
- **MUST** Options com `ValidateDataAnnotations()` (ou `Validate`) e `ValidateOnStart()`: faltou configuração ou segredo, o app não sobe.

## 3. Controllers

Cada action faz três coisas: **adapta a entrada HTTP → chama a interface do use case → converte o resultado em HTTP**.

- **MUST** O use case é recebido na action por `[FromServices]`; o construtor do controller recebe só dependências comuns a todas as actions (ex.: `ILogger<T>`).
- **MUST** Todo parâmetro declara a origem (`[FromRoute]`, `[FromQuery]`, `[FromBody]`, `[FromHeader]`, `[FromServices]`); única exceção: `CancellationToken`.
- **MUST** Envelope `ApiResponse<T>` em todas as respostas; o middleware global responde 500 sem expor detalhes internos.
- **MUST** Autorização HTTP (`[Authorize]`) na borda; regras sobre recursos também no use case.

## 4. Logs estruturados

- **MUST** Logs em classes `internal static partial class <Classe>Logs` com `[LoggerMessage]`, marcadas com `[ExcludeFromCodeCoverage]`, no mesmo diretório da classe que loga: controller (entrada), use case e cliente externo (infra).
- **MUST** Nada de `logger.LogInformation("...")` direto: o build falha (`CA1848` como erro).
- **MUST** Eventos de início, sucesso, rejeição e falha; rejeição com `ErrorCode` e `Reason`.
- **MUST** Templates constantes com propriedades estruturadas (`{CampaignId}`), nunca interpolação; `EventId` único dentro de cada classe de logs.
- **MUST** O controller registra o `TraceId` (`Activity.Current?.TraceId`); use case e infra herdam pelo escopo.
- **MUST NOT** registrar tokens, senhas, documentos (CPF), e-mails ou corpos completos.
- **MUST** A exceção completa é registrada uma vez, no ponto que a trata.

## 5. Estilo de código

- **MUST** Linha em branco entre statements do mesmo bloco (regra **FJC0001**, erro de build). O code fix do analyzer (`dotnet format analyzers --diagnostics FJC0001`) corrige automaticamente.
- **MUST** Métodos, construtores e funções locais com corpo em bloco (`IDE0021`, `IDE0022`, `IDE0061`); propriedades e acessores com `=>` (`.editorconfig`).
- **MUST** `if` explícito para separar falha e sucesso; chaves em todo bloco; early return.
- **MUST** Nomes completos: `cancellationToken`, `request` — nunca `ct`, `req`.
- **MUST** Build com 0 avisos (`TreatWarningsAsErrors`, `EnforceCodeStyleInBuild`).

## 6. Configuração

- **MUST** `appsettings.json` sem segredo nem endereço de ambiente; valores locais em `appsettings.Development.json` (não vai para a imagem).
- **MUST** Em dsv/prd a configuração vem do repositório `<serviço>-config` (`environments/appsettings.<amb>.json`), montada em `config/appsettings.json`. Segredos entram como `"infisical:<Chave>"` e chegam como variável de ambiente, que sempre vence o JSON.

## 7. Testes

| Projeto         | Escopo                                                                 |
| --------------- | ---------------------------------------------------------------------- |
| UnitTests       | Use cases, clientes externos (Refit real + handler controlado), handlers, middlewares e o analyzer FJC0001 |
| IntegratedTests | A Web API inteira em memória (`WebApplicationFactory`), um endpoint por vez; só as bordas (API externa, identidade) são substituídas |

- **MUST** Nome `Given_<Contexto>_When_<Ação>_Then_<Resultado>`; corpo em Arrange / Act / Assert.
- **MUST** UnitTests espelham a pasta do código testado (`Application/Features/<Contexto>/<Ação>/`, `WebApi/...`).
- **MUST** Cobertura de linhas ≥ 80% (unit + integrated), verificada no CI.

## 8. Git e CI

- **MUST** Branch com prefixo `feat/`, `fix/`, `chore/`, `docs/`, `refactor/` ou `test/`; nunca trabalhar na `main`.
- **MUST** Conventional Commits.
- O CI (`Flaviojcf/flaviojcf-pipelines`, `@main`) compila, roda UnitTests e IntegratedTests, mede cobertura, faz varredura de segredos/dependências e valida a imagem Docker.

## 9. Checklist de PR

- [ ] Fatia nova em `Features/<Contexto>/<Ação>/`, com use case, contratos, erros, settings validadas e `DependencyInjection.cs`.
- [ ] Controller só adapta HTTP; use case por `[FromServices]`; origem explícita em todo parâmetro.
- [ ] Logs `[LoggerMessage]` na entrada, no use case e na infra, sem dados sensíveis.
- [ ] Nenhum segredo no `appsettings.json`; config do ambiente no repositório de config.
- [ ] Testes unitários e integrados nos lugares e nomes definidos; build, testes e cobertura verdes.
