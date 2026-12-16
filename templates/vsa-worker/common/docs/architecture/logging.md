# Logs estruturados

Os logs usam `[LoggerMessage]`, uma classe por contexto, no diretório da classe que loga.
Chamadas diretas como `logger.LogInformation("...")` quebram o build (`CA1848`).

| Ponto | Classe de logs | Eventos |
| --- | --- | --- |
| Entrada (consumidor) | `Features/SampleEvent/SampleEventConsumerLogs.cs` | evento recebido, tratado |
| Use case | `Features/SampleEvent/ProcessSampleEventUseCaseLogs.cs` | início, rejeição (`ErrorCode`, `Reason`), sucesso |
| Infra Kafka | `Common/Kafka/BaseKafkaConsumerLogs.cs`, `KafkaConsumerFactoryLogs.cs` | início/fim do consumidor, erro de consumo, mensagem inválida, commit |
| Integração de saída | `Common/Services/SampleNotificationServiceLogs.cs` | notificação enviada (sem destinatário nem conteúdo) |
| Saúde | `Worker/Health/KafkaConsumerHealthCheckLogs.cs` | consumidor parado ou travado |

```csharp
[ExcludeFromCodeCoverage]
internal static partial class SampleEventConsumerLogs
{
    [LoggerMessage(1, LogLevel.Information, "SampleEvent {EventId} received from Kafka.")]
    public static partial void LogSampleEventReceived(this ILogger logger, Guid eventId);
}
```

Nunca registre destinatários, e-mails, tokens, senhas ou o corpo das mensagens.
