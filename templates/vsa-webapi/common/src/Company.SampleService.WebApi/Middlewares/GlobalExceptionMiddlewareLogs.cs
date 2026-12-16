using System.Diagnostics.CodeAnalysis;

namespace Company.SampleService.WebApi.Middlewares;

[ExcludeFromCodeCoverage]
internal static partial class GlobalExceptionMiddlewareLogs
{
    [LoggerMessage(1, LogLevel.Error, "Unhandled exception while processing {Method} {Path} with trace {TraceId}.")]
    public static partial void LogUnhandledException(this ILogger logger, Exception exception, string method, string path, string traceId);
}
