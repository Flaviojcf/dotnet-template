using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;

namespace Company.SampleService.Infrastructure.Http.ExternalQuotes;

[ExcludeFromCodeCoverage]
internal static partial class ExternalQuoteClientLogs
{
    [LoggerMessage(LogLevel.Information, "External quote received in {ElapsedMilliseconds} ms.")]
    public static partial void LogZenQuoteReceived(this ILogger logger, double elapsedMilliseconds);

    [LoggerMessage(LogLevel.Warning, "External quote request failed with status {StatusCode} after {ElapsedMilliseconds} ms.")]
    public static partial void LogZenQuoteFailed(this ILogger logger, int statusCode, double elapsedMilliseconds, Exception exception);

    [LoggerMessage(LogLevel.Warning, "External quote service unreachable after {ElapsedMilliseconds} ms.")]
    public static partial void LogZenQuoteUnreachable(this ILogger logger, double elapsedMilliseconds, Exception exception);
}
