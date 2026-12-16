using System.Net;
using Company.SampleService.Application.Abstractions.Auth;
using Company.SampleService.Application.Features.Campaigns.CheckEligibility.Auth;
using FluentAssertions;
using NSubstitute;

namespace Company.SampleService.UnitTests.Application.Features.Campaigns.CheckEligibility.Auth;

public sealed class ForwardUserBearerTokenHandlerTests
{
    [Fact]
    public async Task Given_CurrentUserToken_When_SendAsync_Then_ForwardsItAsBearer()
    {
        // Arrange
        var accessor = Substitute.For<ICurrentBearerTokenAccessor>();

        accessor.GetBearerToken().Returns("user-token");

        var inner = new RecordingHandler();

        using var invoker = new HttpMessageInvoker(new ForwardUserBearerTokenHandler(accessor) { InnerHandler = inner });

        // Act
        await invoker.SendAsync(new HttpRequestMessage(HttpMethod.Get, "https://example.invalid"), CancellationToken.None);

        // Assert
        inner.Authorization.Should().Be("Bearer user-token");
    }

    [Fact]
    public async Task Given_NoCurrentUserToken_When_SendAsync_Then_SendsWithoutAuthorization()
    {
        // Arrange
        var accessor = Substitute.For<ICurrentBearerTokenAccessor>();

        accessor.GetBearerToken().Returns((string?)null);

        var inner = new RecordingHandler();

        using var invoker = new HttpMessageInvoker(new ForwardUserBearerTokenHandler(accessor) { InnerHandler = inner });

        // Act
        await invoker.SendAsync(new HttpRequestMessage(HttpMethod.Get, "https://example.invalid"), CancellationToken.None);

        // Assert
        inner.Authorization.Should().BeNull();
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public string? Authorization { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Authorization = request.Headers.Authorization?.ToString();

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }
}
