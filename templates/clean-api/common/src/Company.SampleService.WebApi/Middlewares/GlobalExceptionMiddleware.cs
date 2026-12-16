using System.Net;
using System.Text.Json;
using Company.SampleService.WebApi.Models;

namespace Company.SampleService.WebApi.Middlewares;

public sealed class GlobalExceptionMiddleware
{
    private const string UnexpectedErrorMessage = "An unexpected error occurred.";

    /// <summary>Same casing as the controllers (camelCase).</summary>
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;

        _logger = logger;
    }

    public async Task Invoke(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception exception)
        {
            _logger.LogUnhandledException(exception, context.Request.Method, context.Request.Path);

            await WriteResponse(context, HttpStatusCode.InternalServerError, UnexpectedErrorMessage);
        }
    }

    private static Task WriteResponse(HttpContext context, HttpStatusCode statusCode, string message)
    {
        context.Response.StatusCode = (int)statusCode;

        context.Response.ContentType = "application/json";

        var payload = JsonSerializer.Serialize(ApiResponse<string>.FromFailure(message), SerializerOptions);

        return context.Response.WriteAsync(payload);
    }
}
