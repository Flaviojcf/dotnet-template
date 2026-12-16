using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;

namespace Company.SampleService.Application.Features.SampleEvent;

[ExcludeFromCodeCoverage]
internal static partial class ProcessSampleEventUseCaseLogs
{
    [LoggerMessage(1, LogLevel.Information, "Processing SampleEvent {EventId}.")]
    public static partial void LogProcessSampleEventStarted(this ILogger logger, Guid eventId);

    [LoggerMessage(2, LogLevel.Information, "SampleEvent {EventId} processed.")]
    public static partial void LogProcessSampleEventCompleted(this ILogger logger, Guid eventId);

    [LoggerMessage(3, LogLevel.Warning, "SampleEvent {EventId} rejected with error code {ErrorCode}: {Reason}")]
    public static partial void LogProcessSampleEventRejected(this ILogger logger, Guid eventId, string errorCode, string reason);
}
