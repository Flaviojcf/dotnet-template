using System.Diagnostics.CodeAnalysis;

namespace Company.SampleService.WebApi.Middlewares;

[ExcludeFromCodeCoverage]
internal static partial class GlobalExceptionMiddlewareLogs
{
    [LoggerMessage(LogLevel.Error, "Unhandled exception while processing {HttpMethod} {RequestPath}.")]
    public static partial void LogUnhandledException(this ILogger logger, Exception exception, string httpMethod, string requestPath);
}
