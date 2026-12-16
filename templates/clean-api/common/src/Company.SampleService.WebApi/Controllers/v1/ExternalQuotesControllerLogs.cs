using System.Diagnostics.CodeAnalysis;
using Company.SampleService.Domain;

namespace Company.SampleService.WebApi.Controllers.v1;

[ExcludeFromCodeCoverage]
internal static partial class ExternalQuotesControllerLogs
{
    [LoggerMessage(LogLevel.Information, "Get zen quote request received with trace {TraceId}.")]
    public static partial void LogGetZenQuoteReceived(this ILogger logger, string traceId);

    [LoggerMessage(LogLevel.Information, "Get zen quote request completed.")]
    public static partial void LogGetZenQuoteCompleted(this ILogger logger);

    [LoggerMessage(LogLevel.Warning, "Get zen quote request failed with error code {ErrorCode} and type {ErrorType}.")]
    public static partial void LogGetZenQuoteFailed(this ILogger logger, string errorCode, ErrorType errorType);
}
