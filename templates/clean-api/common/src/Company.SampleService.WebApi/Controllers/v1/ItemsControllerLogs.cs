using System.Diagnostics.CodeAnalysis;
using Company.SampleService.Domain;

namespace Company.SampleService.WebApi.Controllers.v1;

[ExcludeFromCodeCoverage]
internal static partial class ItemsControllerLogs
{
    [LoggerMessage(LogLevel.Information, "Create item request received for name {ItemName} with trace {TraceId}.")]
    public static partial void LogCreateItemReceived(this ILogger logger, string itemName, string traceId);

    [LoggerMessage(LogLevel.Information, "Create item request completed for item {ItemId}.")]
    public static partial void LogCreateItemCompleted(this ILogger logger, Guid itemId);

    [LoggerMessage(LogLevel.Warning, "Create item request failed with error code {ErrorCode} and type {ErrorType}.")]
    public static partial void LogCreateItemFailed(this ILogger logger, string errorCode, ErrorType errorType);

    [LoggerMessage(LogLevel.Information, "Get item request received for item {ItemId} with trace {TraceId}.")]
    public static partial void LogGetItemByIdReceived(this ILogger logger, Guid itemId, string traceId);

    [LoggerMessage(LogLevel.Information, "Get item request completed for item {ItemId}.")]
    public static partial void LogGetItemByIdCompleted(this ILogger logger, Guid itemId);

    [LoggerMessage(LogLevel.Warning, "Get item request failed for item {ItemId} with error code {ErrorCode} and type {ErrorType}.")]
    public static partial void LogGetItemByIdFailed(this ILogger logger, Guid itemId, string errorCode, ErrorType errorType);
}
