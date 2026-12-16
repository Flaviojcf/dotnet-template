using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;

namespace Company.SampleService.Infrastructure.MongoDb.Persistence.Repositories;

[ExcludeFromCodeCoverage]
internal static partial class ItemRepositoryLogs
{
    [LoggerMessage(LogLevel.Debug, "Item {ItemId} inserted in MongoDB.")]
    public static partial void LogItemInserted(this ILogger logger, Guid itemId);

    [LoggerMessage(LogLevel.Debug, "Item {ItemId} looked up in MongoDB with found {Found}.")]
    public static partial void LogItemLookedUp(this ILogger logger, Guid itemId, bool found);

    [LoggerMessage(LogLevel.Debug, "Item name checked in MongoDB with exists {Exists}.")]
    public static partial void LogItemNameChecked(this ILogger logger, bool exists);
}
