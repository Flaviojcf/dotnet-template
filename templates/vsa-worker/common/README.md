# Company.SampleService

Worker .NET 10 gerado pelo template **VSA Worker** (`vsa-worker`), organizado em fatias verticais.
Documentação completa no TechDocs (`docs/`) e regras para agentes em [`AGENTS.md`](AGENTS.md).

## Projetos

| Projeto | Descrição |
|---|---|
| `src/Company.SampleService.Application` | Fatias (consumidores e use cases), base Kafka e integrações |
| `src/Company.SampleService.Worker` | Host do worker, `/health`, Dockerfile |
| `src/Company.SampleService.CodeStyle.Analyzers` | Analyzer da casa (FJC0001) e o code fix |
| `tests/Company.SampleService.UnitTests` | Testes unitários |
| `tests/Company.SampleService.IntegratedTests` | Testes integrados do host em memória |

## Criar um projeto

```bash
dotnet new vsa-worker -n MinhaEmpresa.MeuWorker --serviceSlug meu-worker
```

| Opção | Padrão | Descrição |
|---|---|---|
| `--useKafka` | `true` | Consumidor Kafka de exemplo (Confluent.Kafka) e health check do consumidor |
| `--useSerilog` | `true` | Logs com Serilog (console; Seq em desenvolvimento e Docker) |
| `--useCiCd` | `true` | Workflows do GitHub Actions que usam `Flaviojcf/flaviojcf-pipelines` |
| `--serviceSlug` | `company-sample-service` | Nome kebab-case usado em imagem, CI/CD e Compose |

## Executar

```bash
dotnet build -c Release
dotnet test -c Release
dotnet run --project src/Company.SampleService.Worker
curl http://localhost:5080/health
```

Com Docker Compose (Kafka, Kafka UI e Seq locais; `/health` em `http://localhost:8082/health`):

```bash
docker compose up -d
```

## Saúde

O worker expõe só `GET /health` (porta 8080 no container), usado pelas probes do cluster. Fica
unhealthy quando um consumidor Kafka para ou deixa de fazer poll por mais de
`KafkaSettings:HeartbeatTimeoutSeconds`.

## Configuração

- `appsettings.json`: sem segredos e sem endereços de ambiente.
- `appsettings.Development.json`: valores só de desenvolvimento local (não vai para a imagem).
- dsv/prd: `environments/appsettings.<amb>.json` do repositório `company-sample-service-config`, montado em
  `config/appsettings.json`; segredos como `"infisical:<Chave>"`, entregues por variável de ambiente.
- As options são validadas na inicialização: se faltar configuração, o worker não sobe.

## CI/CD

- PR: build, testes unitários e integrados, cobertura (≥ 80%), varreduras e build da imagem.
- Push na `main`: publica a imagem e atualiza `environments/dsv.yaml` no repositório de config.
- Promoção para PRD: workflow manual **Promote to PRD**.
- Dependabot: NuGet, GitHub Actions e Docker, semanal, com minor e patch agrupados.
