# Logs estruturados

Os logs usam o source generator `[LoggerMessage]`, uma classe por contexto, no mesmo diretório da
classe que loga. Chamadas diretas como `logger.LogInformation("...")` quebram o build (`CA1848`).

| Ponto | Classe de logs | Eventos |
| --- | --- | --- |
| Entrada HTTP | `WebApi/Controllers/v1/CampaignsControllerLogs.cs` | requisição recebida, concluída, falhou (com `TraceId`) |
| Use case | `Features/Campaigns/CheckEligibility/CheckCampaignEligibilityUseCaseLogs.cs` | início, rejeição (`ErrorCode`, `Reason`), falha, sucesso |
| Infra (API externa) | `Features/Campaigns/CheckEligibility/Downstream/CampaignEligibilityClientLogs.cs` | chamada, resposta, status de erro, timeout, cancelamento |
| Erro inesperado | `WebApi/Middlewares/GlobalExceptionMiddlewareLogs.cs` | exceção não tratada (registrada uma vez) |

```csharp
[ExcludeFromCodeCoverage]
internal static partial class CampaignsControllerLogs
{
    [LoggerMessage(1, LogLevel.Information, "Check eligibility request received for campaign {CampaignId} with trace {TraceId}.")]
    public static partial void LogCheckEligibilityReceived(this ILogger logger, Guid campaignId, string traceId);
}
```

Regras:

- templates constantes com propriedades estruturadas, nunca interpolação;
- `EventId` único dentro de cada classe;
- sem tokens, documentos (CPF), e-mails ou corpos completos nos logs;
- a exceção completa aparece uma vez, no ponto que a trata.
