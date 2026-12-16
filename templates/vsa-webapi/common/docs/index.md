# Company.SampleService

Web API .NET 10 gerada pelo template **VSA Web API** (`vsa-webapi`). O código é organizado em
fatias verticais: cada funcionalidade tem a própria pasta em `src/Company.SampleService.Application/Features`,
com use case, contratos, cliente externo, erros, settings e registro de DI.

## Visão geral

| Projeto | Papel |
| --- | --- |
| `Company.SampleService.Application` | Fatias verticais: use cases, clientes Refit + Polly, settings validadas |
| `Company.SampleService.WebApi` | Controllers, middlewares, autenticação JWT, Swagger, OpenTelemetry, `/health` |
| `Company.SampleService.CodeStyle.Analyzers` | Analyzer da casa (FJC0001: linha em branco entre statements) |
| `tests/Company.SampleService.UnitTests` | Testes unitários das fatias, da borda HTTP e do analyzer |
| `tests/Company.SampleService.IntegratedTests` | A API inteira em memória, com as bordas externas substituídas |

## Fatia de exemplo

`GET /api/v1/campaigns/{campaignId}/eligibility?donorDocument=...&amount=...` consulta a API de
campanhas (`CampaignApi`) e responde se o doador pode contribuir. Com autenticação ligada, o token
do usuário é repassado à API de campanhas.

```mermaid
sequenceDiagram
  participant C as Cliente
  participant W as CampaignsController
  participant U as CheckCampaignEligibilityUseCase
  participant D as CampaignEligibilityClient (Refit + Polly)
  participant A as Campaign API
  C->>W: GET /api/v1/campaigns/{id}/eligibility
  W->>U: ExecuteAsync(request)
  U->>U: valida entrada
  U->>D: CheckAsync(request)
  D->>A: GET /api/v1/campaigns/{id}/eligibility
  A-->>D: 200 / erro
  D-->>U: Result
  U-->>W: Result
  W-->>C: ApiResponse (200, 400 ou 502)
```

## Executar localmente

```bash
dotnet build -c Release
dotnet test -c Release
dotnet run --project src/Company.SampleService.WebApi
```

Os valores locais (URL da API de campanhas e do Keycloak) ficam em
`src/Company.SampleService.WebApi/appsettings.Development.json`.

## Ambientes

O deploy é GitOps: o push na `main` publica a imagem e atualiza `environments/dsv.yaml` no
repositório `company-sample-service-config`. A configuração da aplicação por ambiente fica em
`environments/appsettings.dsv.json` e `environments/appsettings.prd.json` do mesmo repositório
(ver [Configuração e segredos](architecture/configuration.md)).
