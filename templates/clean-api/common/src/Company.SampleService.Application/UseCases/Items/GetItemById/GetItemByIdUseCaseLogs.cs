using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;

namespace Company.SampleService.Application.UseCases.Items.GetItemById;

[ExcludeFromCodeCoverage]
internal static partial class GetItemByIdUseCaseLogs
{
    [LoggerMessage(LogLevel.Information, "Item {ItemId} found.")]
    public static partial void LogItemFound(this ILogger logger, Guid itemId);

    [LoggerMessage(LogLevel.Warning, "Get item {ItemId} rejected with error code {ErrorCode} and reason {Reason}.")]
    public static partial void LogGetItemByIdRejected(this ILogger logger, Guid itemId, string errorCode, string reason);
}
