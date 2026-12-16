# Company.SampleService

API gerada com o template **Modular Clean Architecture** (`cleanarchapi`).

Antes de alterar o código (pessoas ou agentes), leia o [`AGENTS.md`](AGENTS.md): ele define as
regras de camadas, estrutura de pastas, logs, estilo de código e testes. Os exemplos completos
por camada, com o código deste projeto, ficam em [`docs/`](docs/index.md) (publicados no
TechDocs do Backstage pelo `mkdocs.yml`).

## Projetos

| Projeto | Descrição |
|---|---|
| `Domain` | Entidades, erros de domínio, interfaces de repositório, `Result` |
| `Application` | Use cases (um por ação), validação, contratos de serviços externos e de mensageria |
| `Infrastructure.Http` | Cliente HTTP de exemplo com Refit + Polly |
| `Infrastructure.Auth` | JWT e hash de senha com BCrypt _(opcional)_ |
| `Infrastructure.SqlServer` | EF Core + SQL Server _(opcional)_ |
| `Infrastructure.PostgreSql` | EF Core + PostgreSQL _(opcional)_ |
| `Infrastructure.MongoDb` | MongoDB.Driver _(opcional)_ |
| `Infrastructure.Kafka` | Publicação de mensagens com Confluent.Kafka _(opcional)_ |
| `WebApi` | ASP.NET Core: controllers, middleware, composição da DI |
| `CodeStyle.Analyzers` | Analyzer da casa (regra FJC0001), aplicado a todos os projetos |
| `CommonTestsUtilities` | Builders e dublês compartilhados pelos testes |
| `UnitTests` | Entidades, use cases e analyzer |
| `IntegratedTests` | Endpoints pelo pipeline HTTP real e adapters de infraestrutura contra banco e broker reais (Testcontainers, exige Docker) |
| `FunctionalTests` | Cenários BDD com Reqnroll |

## Rodando

```bash
dotnet build -c Release   # avisos são erros
dotnet test -c Release

# Dependências locais (bancos, Kafka, Seq) e a API
docker compose up -d
dotnet run --project src/Company.SampleService.WebApi
```

`dotnet run` sobe no ambiente `Development` e usa os valores locais de
`appsettings.Development.json`. O `appsettings.json` não guarda segredos; nos ambientes, a
configuração vem do repositório `company-sample-service-config` e os segredos do Infisical.
Veja [`docs/configuration.md`](docs/configuration.md).

## Estrutura

```text
src/
  Company.SampleService.Domain/
  Company.SampleService.Application/
  Company.SampleService.Infrastructure.Http/
  Company.SampleService.Infrastructure.Auth/        # --useAuth
  Company.SampleService.Infrastructure.SqlServer/   # --useSqlServer
  Company.SampleService.Infrastructure.PostgreSql/  # --usePostgreSql
  Company.SampleService.Infrastructure.MongoDb/     # --useMongoDB
  Company.SampleService.Infrastructure.Kafka/       # --useKafka
  Company.SampleService.WebApi/
  Company.SampleService.CodeStyle.Analyzers/
tests/
  Company.SampleService.CommonTestsUtilities/
  Company.SampleService.UnitTests/
  Company.SampleService.IntegratedTests/
  Company.SampleService.FunctionalTests/
docs/                                               # TechDocs (mkdocs.yml)
```

## Opções do template

Gerado pelo portal (Backstage) ou com `dotnet new cleanarchapi -n <Nome>`. Todas as opções são
booleanas: `--<opção> true|false`.

| Opção | Padrão | Descrição |
|---|---|---|
| `--useSqlServer` | `true` | EF Core com SQL Server |
| `--usePostgreSql` | `false` | EF Core com PostgreSQL |
| `--useMongoDB` | `false` | MongoDB.Driver |
| `--useKafka` | `false` | Publicação de mensagens no Kafka |
| `--useFluentValidation` | `true` | Validação de entrada com FluentValidation |
| `--useSerilog` | `true` | Logs no console com Serilog |
| `--useOpenTelemetry` | `true` | Traces e métricas com OpenTelemetry |
| `--useSwagger` | `true` | Swagger + versionamento de API |
| `--useAuth` | `true` | JWT Bearer + BCrypt |
| `--useCiCd` | `true` | Workflows do GitHub Actions que chamam `Flaviojcf/flaviojcf-pipelines` |
| `--serviceSlug` | `company-sample-service` | Nome kebab-case usado no CI/CD, na imagem e no Kubernetes |

Exemplo, PostgreSQL + Kafka sem autenticação:

```bash
dotnet new cleanarchapi -n MinhaEmpresa.MeuServico \
  --serviceSlug meu-servico \
  --useSqlServer false --usePostgreSql true --useKafka true --useAuth false
```

## CI/CD

- `.github/workflows/dotnet-service-ci.yml`: build, testes e cobertura em cada PR.
- `.github/workflows/gitops-delivery.yml`: no merge em `main`, publica a imagem e entrega em dsv.
- `.github/workflows/promote-prd.yml`: promoção manual para prd.
- `.github/workflows/branch-name-check.yml`: padrão de nome de branch do workflow base.
- `.github/dependabot.yml`: atualizações semanais de NuGet, GitHub Actions e Docker.

Os workflows reutilizáveis de `Flaviojcf/flaviojcf-pipelines` são referenciados por `@main`.
