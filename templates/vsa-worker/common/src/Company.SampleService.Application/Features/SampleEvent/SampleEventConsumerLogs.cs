using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;

namespace Company.SampleService.Application.Features.SampleEvent;

[ExcludeFromCodeCoverage]
internal static partial class SampleEventConsumerLogs
{
    [LoggerMessage(1, LogLevel.Information, "SampleEvent {EventId} received from Kafka.")]
    public static partial void LogSampleEventReceived(this ILogger logger, Guid eventId);

    [LoggerMessage(2, LogLevel.Information, "SampleEvent {EventId} handled with processed {Processed}.")]
    public static partial void LogSampleEventHandled(this ILogger logger, Guid eventId, bool processed);
}
