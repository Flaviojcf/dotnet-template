using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;

namespace Company.SampleService.Application.Common.Services;

[ExcludeFromCodeCoverage]
internal static partial class SampleNotificationServiceLogs
{
    [LoggerMessage(1, LogLevel.Information, "Sample notification sent with {MessageLength} characters.")]
    public static partial void LogSampleNotificationSent(this ILogger logger, int messageLength);
}
