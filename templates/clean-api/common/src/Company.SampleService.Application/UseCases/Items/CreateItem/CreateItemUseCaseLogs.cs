using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;

namespace Company.SampleService.Application.UseCases.Items.CreateItem;

[ExcludeFromCodeCoverage]
internal static partial class CreateItemUseCaseLogs
{
    [LoggerMessage(LogLevel.Information, "Item {ItemId} created.")]
    public static partial void LogItemCreated(this ILogger logger, Guid itemId);

    [LoggerMessage(LogLevel.Warning, "Create item rejected with error code {ErrorCode} and reason {Reason}.")]
    public static partial void LogCreateItemRejected(this ILogger logger, string errorCode, string reason);
}
