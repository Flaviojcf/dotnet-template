using System.Diagnostics.CodeAnalysis;

namespace Company.SampleService.Worker.Health;

[ExcludeFromCodeCoverage]
internal static partial class KafkaConsumerHealthCheckLogs
{
    [LoggerMessage(1, LogLevel.Warning, "Kafka consumer {Consumer} reported unhealthy: {Reason}")]
    public static partial void LogKafkaConsumerUnhealthy(this ILogger logger, string consumer, string reason);
}
