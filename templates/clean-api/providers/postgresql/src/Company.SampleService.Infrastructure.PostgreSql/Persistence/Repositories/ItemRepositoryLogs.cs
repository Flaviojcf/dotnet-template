using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;

namespace Company.SampleService.Infrastructure.PostgreSql.Persistence.Repositories;

[ExcludeFromCodeCoverage]
internal static partial class ItemRepositoryLogs
{
    [LoggerMessage(LogLevel.Debug, "Item {ItemId} staged for insert in PostgreSql.")]
    public static partial void LogItemStaged(this ILogger logger, Guid itemId);

    [LoggerMessage(LogLevel.Debug, "Item {ItemId} looked up in PostgreSql with found {Found}.")]
    public static partial void LogItemLookedUp(this ILogger logger, Guid itemId, bool found);

    [LoggerMessage(LogLevel.Debug, "Item name checked in PostgreSql with exists {Exists}.")]
    public static partial void LogItemNameChecked(this ILogger logger, bool exists);
}
