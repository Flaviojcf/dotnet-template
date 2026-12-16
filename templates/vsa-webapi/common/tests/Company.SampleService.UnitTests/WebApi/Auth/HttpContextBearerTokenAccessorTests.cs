using Company.SampleService.WebApi.Auth;
using FluentAssertions;
using Microsoft.AspNetCore.Http;

namespace Company.SampleService.UnitTests.WebApi.Auth;

public sealed class HttpContextBearerTokenAccessorTests
{
    [Theory]
    [InlineData("Bearer abc.def", "abc.def")]
    [InlineData("bearer   abc.def  ", "abc.def")]
    [InlineData("Basic dXNlcjpwYXNz", null)]
    [InlineData("", null)]
    public void Given_AuthorizationHeader_When_GetBearerToken_Then_ReturnsOnlyBearerTokens(string header, string? expected)
    {
        // Arrange
        var context = new DefaultHttpContext();

        context.Request.Headers.Authorization = header;

        var sut = new HttpContextBearerTokenAccessor(new HttpContextAccessor { HttpContext = context });

        // Act
        var token = sut.GetBearerToken();

        // Assert
        token.Should().Be(expected);
    }

    [Fact]
    public void Given_NoHttpContext_When_GetBearerToken_Then_ReturnsNull()
    {
        // Arrange
        var sut = new HttpContextBearerTokenAccessor(new HttpContextAccessor());

        // Act
        var token = sut.GetBearerToken();

        // Assert
        token.Should().BeNull();
    }
}
