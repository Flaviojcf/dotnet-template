# Company.SampleService

Worker .NET 10 gerado pelo template **VSA Worker** (`vsa-worker`). Cada evento consumido é uma
fatia vertical em `src/Company.SampleService.Application/Features`, com consumidor, use case e logs.

## Visão geral

| Projeto | Papel |
| --- | --- |
| `Company.SampleService.Application` | Fatias (consumidores e use cases), base Kafka, monitor de consumidores, integrações |
| `Company.SampleService.Worker` | Host: hosted services, Serilog e o endpoint `/health` (Kestrel, porta 8080 no container) |
| `Company.SampleService.CodeStyle.Analyzers` | Analyzer da casa (FJC0001: linha em branco entre statements) |
| `tests/Company.SampleService.UnitTests` | Testes unitários |
| `tests/Company.SampleService.IntegratedTests` | O host inteiro em memória, com o broker substituído |

## Fatia de exemplo

```mermaid
sequenceDiagram
  participant K as Kafka (sample-event)
  participant C as SampleEventConsumer
  participant U as ProcessSampleEventUseCase
  participant N as SampleNotificationService
  K->>C: mensagem JSON
  C->>C: desserializa (inválida → log + commit)
  C->>U: ExecuteAsync(evento) num escopo novo
  U->>U: valida destinatário e mensagem
  U->>N: SendAsync
  C->>K: commit do offset
```

## Executar localmente

```bash
docker compose up -d kafka        # broker local (opcional)
dotnet run --project src/Company.SampleService.Worker
curl http://localhost:5080/health
```

## Ambientes

O chart da plataforma (`kind: worker`) cria as probes de liveness e readiness em `GET /health`
na porta `8080`. A configuração por ambiente fica no repositório `company-sample-service-config`
(ver [Configuração e segredos](architecture/configuration.md)).
