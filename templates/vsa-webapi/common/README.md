# Company.SampleService

Web API .NET 10 gerada pelo template **VSA Web API** (`vsa-webapi`), organizada em fatias verticais.
Documentação completa no TechDocs (`docs/`) e regras para agentes em [`AGENTS.md`](AGENTS.md).

## Projetos

| Projeto | Descrição |
|---|---|
| `src/Company.SampleService.Application` | Fatias verticais: use cases, clientes Refit + Polly, erros e settings validadas |
| `src/Company.SampleService.WebApi` | Controllers, middlewares, autenticação, pipeline HTTP, Dockerfile |
| `src/Company.SampleService.CodeStyle.Analyzers` | Analyzer da casa (FJC0001) e o code fix |
| `tests/Company.SampleService.UnitTests` | Testes unitários |
| `tests/Company.SampleService.IntegratedTests` | Testes integrados da API em memória |

## Criar um projeto

```bash
dotnet new vsa-webapi -n MinhaEmpresa.MinhaApi --serviceSlug minha-api
```

| Opção | Padrão | Descrição |
|---|---|---|
| `--useSerilog` | `true` | Logs com Serilog no console |
| `--useOpenTelemetry` | `true` | Traces e métricas com OpenTelemetry |
| `--useSwagger` | `true` | Documentação Swagger/OpenAPI |
| `--useAuth` | `true` | Autenticação JWT e repasse do token do usuário às APIs chamadas |
| `--useCiCd` | `true` | Workflows do GitHub Actions que usam `Flaviojcf/flaviojcf-pipelines` |
| `--serviceSlug` | `company-sample-service` | Nome kebab-case usado em imagem, CI/CD e Compose |

## Executar

```bash
dotnet build -c Release
dotnet test -c Release
dotnet run --project src/Company.SampleService.WebApi
```

Com Docker Compose (`ASPNETCORE_ENVIRONMENT=Docker`):

```bash
docker compose up -d
```

## Configuração

- `appsettings.json`: sem segredos e sem endereços de ambiente.
- `appsettings.Development.json`: valores só de desenvolvimento local (não vai para a imagem).
- dsv/prd: `environments/appsettings.<amb>.json` do repositório `company-sample-service-config`, montado em
  `config/appsettings.json`; segredos como `"infisical:<Chave>"`, entregues por variável de ambiente.
- As options são validadas na inicialização: se faltar configuração, o app não sobe.

## CI/CD

- PR: build, testes unitários e integrados, cobertura (≥ 80%), varreduras e build da imagem.
- Push na `main`: publica a imagem e atualiza `environments/dsv.yaml` no repositório de config.
- Promoção para PRD: workflow manual **Promote to PRD**.
- Dependabot: NuGet, GitHub Actions e Docker, semanal, com minor e patch agrupados.
