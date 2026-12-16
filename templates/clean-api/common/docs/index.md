# Company.SampleService

API .NET 10 gerada pelo template **Modular Clean Architecture** (`cleanarchapi`) do portal de
desenvolvedores.

Antes de alterar o código (pessoas ou agentes), leia o `AGENTS.md` na raiz do repositório: ele
define as regras de camadas, estrutura de pastas, logs, estilo e testes. As páginas abaixo
mostram o código real do projeto, camada por camada.

## Camadas

```text
WebApi ───────────────► Application ───► Domain
   │                         ▲             ▲
   │ (só composição de DI)   │ implementa  │ implementa
   └──────► Infrastructure.* ┴─────────────┘
```

| Página | Conteúdo |
|---|---|
| [Domain](architecture/domain.md) | Entidade `Item`, erros, repositório, `Result` |
| [Application](architecture/application.md) | Use cases `CreateItem`, `GetItemById` e `GetZenQuote`, validação, mensagens |
| [Infrastructure](architecture/infrastructure.md) | Bancos, cliente HTTP (Refit), Kafka, Auth |
| [WebApi](architecture/webapi.md) | Controllers, conversão de erros, middleware, Program.cs |
| [Logs estruturados](architecture/logging.md) | `[LoggerMessage]` em controller, use case e infraestrutura |
| [Estilo de código](architecture/code-style.md) | Analyzer FJC0001 e regras verificadas no build |
| [Testes](architecture/testing.md) | Unitários, integrados e funcionais |
| [Configuração](configuration.md) | appsettings por ambiente, Infisical e validação na inicialização |

## Endpoints de exemplo

| Método | Rota | Use case |
|---|---|---|
| `POST` | `/api/v1/items` | `CreateItem` |
| `GET` | `/api/v1/items/{id}` | `GetItemById` |
| `GET` | `/api/v1/externalquotes/zen` | `GetZenQuote` |
| `GET` | `/health` | health checks |

## Rodando localmente

```bash
docker compose up -d       # dependências (bancos, Kafka, Seq) e a API
dotnet build -c Release    # avisos são erros
dotnet test -c Release
dotnet run --project src/Company.SampleService.WebApi
```

## Entrega

- PR para `main`: CI de `Flaviojcf/flaviojcf-pipelines` (build, testes, cobertura, imagem).
- Merge em `main`: publica a imagem e atualiza `environments/dsv.yaml` no repositório
  `company-sample-service-config`; o Argo CD aplica em dsv.
- Promoção para prd: workflow manual **Promote to PRD**, que copia a imagem de dsv quando
  `environments/prd.yaml` está com `enabled: true`.
