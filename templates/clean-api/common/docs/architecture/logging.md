# Logs estruturados

Regras na seção 7 do `AGENTS.md`, na raiz do repositório. Todo log usa o source generator
do .NET (`[LoggerMessage]`): sem `logger.LogInformation("...")` e sem string interpolada. A regra
`CA1848` está como erro no `.editorconfig`, então o build falha se alguém chamar os métodos
`Log*` direto.

## Formato

Uma classe `internal static partial class <Classe>Logs` por contexto, no mesmo diretório da
classe que loga, com métodos de extensão sobre `ILogger`:

```csharp
using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;

namespace Company.SampleService.Application.UseCases.Items.CreateItem;

[ExcludeFromCodeCoverage]
internal static partial class CreateItemUseCaseLogs
{
    [LoggerMessage(LogLevel.Information, "Item {ItemId} created.")]
    public static partial void LogItemCreated(this ILogger logger, Guid itemId);

    [LoggerMessage(LogLevel.Warning, "Create item rejected with error code {ErrorCode} and reason {Reason}.")]
    public static partial void LogCreateItemRejected(this ILogger logger, string errorCode, string reason);
}
```

- Mensagem constante, em inglês, terminada em ponto, com propriedades estruturadas em
  PascalCase (`{ItemId}`, `{ErrorCode}`).
- O `EventId` não é informado: o gerador calcula um valor estável a partir do nome do método,
  único dentro da classe.
- `[ExcludeFromCodeCoverage]`: o código gerado não conta na cobertura.
- Exceção, quando houver, é um parâmetro `Exception` do método (o gerador a anexa ao evento).

## Onde cada log fica

| Camada | Classe de logs | O que registra |
|---|---|---|
| WebApi | `ItemsControllerLogs`, `ExternalQuotesControllerLogs` | Requisição recebida (com `TraceId`), concluída e falha (`ErrorCode`, `ErrorType`) |
| WebApi | `GlobalExceptionMiddlewareLogs` | Exceção inesperada, uma única vez, com método e caminho |
| Application | `CreateItemUseCaseLogs`, `GetItemByIdUseCaseLogs`, `GetZenQuoteUseCaseLogs` | Sucesso e rejeição (`ErrorCode`, `Reason`) |
| Infrastructure | `ItemRepositoryLogs` (SqlServer, PostgreSql, MongoDb) | Operação no banco e resultado, em `Debug` |
| Infrastructure | `ExternalQuoteClientLogs` | Resposta do serviço externo, status e duração |
| Infrastructure | `KafkaMessagePublisherLogs` | Tópico, partição e offset publicados; código e motivo da falha |

## Correlação

O controller registra o `TraceId` (`Activity.Current?.TraceId`) no log de entrada. Use cases e
infraestrutura herdam o mesmo trace pelo `Activity` da requisição (OpenTelemetry e o escopo de
log do ASP.NET Core); ninguém recebe `traceId` como parâmetro.

## O que nunca registrar

Senhas, tokens, cookies, connection strings, segredos, corpos completos de requisição e dados
pessoais desnecessários. Para identificar algo sensível, registre um identificador ou um hash.

## Níveis

| Nível | Uso |
|---|---|
| `Debug` | Detalhe técnico da infraestrutura (consultas, verificações) |
| `Information` | Início e conclusão de operações de negócio |
| `Warning` | Rejeição prevista (validação, conflito, não encontrado) e falha recuperável de dependência |
| `Error` | Exceção inesperada, registrada uma vez no ponto que a trata |

Com `--useSerilog`, os logs saem no console pelo Serilog (com `Enrich.FromLogContext`); com
`--useOpenTelemetry`, traces e métricas de ASP.NET Core, HttpClient e runtime são exportados com
o `ServiceName` de `Observability`.
