using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;

namespace Company.SampleService.Application.Common.Kafka;

[ExcludeFromCodeCoverage]
internal static partial class KafkaConsumerFactoryLogs
{
    [LoggerMessage(1, LogLevel.Information, "Creating Kafka consumer for group {GroupId} on {BootstrapServers} with protocol {SecurityProtocol}.")]
    public static partial void LogKafkaConsumerCreating(this ILogger logger, string groupId, string bootstrapServers, string securityProtocol);
}
