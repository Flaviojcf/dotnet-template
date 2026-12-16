using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;

namespace Company.SampleService.Infrastructure.Kafka.Messaging;

[ExcludeFromCodeCoverage]
internal static partial class KafkaMessagePublisherLogs
{
    [LoggerMessage(LogLevel.Information, "Message {MessageType} published to topic {TopicName} at partition {Partition} and offset {Offset}.")]
    public static partial void LogMessagePublished(this ILogger logger, string messageType, string topicName, int partition, long offset);

    [LoggerMessage(LogLevel.Warning, "Message {MessageType} not published to topic {TopicName} with error code {ErrorCode} and reason {Reason}.")]
    public static partial void LogMessagePublishFailed(this ILogger logger, string messageType, string topicName, string errorCode, string reason);
}
