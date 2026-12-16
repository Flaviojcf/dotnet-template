using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;

namespace Company.SampleService.Application.Common.Kafka;

[ExcludeFromCodeCoverage]
internal static partial class BaseKafkaConsumerLogs
{
    [LoggerMessage(1, LogLevel.Information, "Kafka consumer {Consumer} started on topic {Topic}.")]
    public static partial void LogKafkaConsumerStarted(this ILogger logger, string consumer, string topic);

    [LoggerMessage(2, LogLevel.Information, "Kafka consumer {Consumer} stopped on topic {Topic}.")]
    public static partial void LogKafkaConsumerStopped(this ILogger logger, string consumer, string topic);

    [LoggerMessage(3, LogLevel.Error, "Error consuming from topic {Topic} with Kafka error code {ErrorCode}.")]
    public static partial void LogKafkaConsumeFailed(this ILogger logger, Exception exception, string topic, string errorCode);

    [LoggerMessage(4, LogLevel.Warning, "Ignoring empty or invalid message from topic {Topic} at partition {Partition} and offset {Offset}.")]
    public static partial void LogKafkaMessageIgnored(this ILogger logger, string topic, int partition, long offset);

    [LoggerMessage(5, LogLevel.Debug, "Committed message from topic {Topic} at partition {Partition} and offset {Offset}.")]
    public static partial void LogKafkaMessageCommitted(this ILogger logger, string topic, int partition, long offset);
}
