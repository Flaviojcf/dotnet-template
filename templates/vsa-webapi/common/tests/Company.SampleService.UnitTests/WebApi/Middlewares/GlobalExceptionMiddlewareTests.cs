using Company.SampleService.WebApi.Middlewares;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

namespace Company.SampleService.UnitTests.WebApi.Middlewares;

public sealed class GlobalExceptionMiddlewareTests
{
    [Fact]
    public async Task Given_UnhandledException_When_Invoked_Then_ReturnsGenericErrorWithoutInternalDetails()
    {
        // Arrange
        var context = new DefaultHttpContext();

        context.Response.Body = new MemoryStream();

        var middleware = new GlobalExceptionMiddleware(
            _ => throw new InvalidOperationException("connection string leaked"),
            NullLogger<GlobalExceptionMiddleware>.Instance);

        // Act
        await middleware.Invoke(context);

        // Assert
        context.Response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);

        context.Response.Body.Position = 0;

        var body = await new StreamReader(context.Response.Body).ReadToEndAsync();

        body.Should().Contain("An unexpected error occurred.").And.NotContain("connection string leaked");
    }
}
