using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;

namespace Company.SampleService.Application.UseCases.ExternalQuotes.GetZenQuote;

[ExcludeFromCodeCoverage]
internal static partial class GetZenQuoteUseCaseLogs
{
    [LoggerMessage(LogLevel.Information, "Zen quote retrieved with {QuoteLength} characters.")]
    public static partial void LogZenQuoteRetrieved(this ILogger logger, int quoteLength);

    [LoggerMessage(LogLevel.Warning, "Get zen quote rejected with error code {ErrorCode} and reason {Reason}.")]
    public static partial void LogGetZenQuoteRejected(this ILogger logger, string errorCode, string reason);
}
