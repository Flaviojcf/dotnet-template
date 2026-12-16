using System.Net;
using Company.SampleService.Domain;
using Company.SampleService.Infrastructure.Http.ExternalQuotes;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Refit;

namespace Company.SampleService.UnitTests.Infrastructure.Http.ExternalQuotes;

public sealed class ExternalQuoteClientTests
{
    [Fact]
    public async Task Given_SuccessfulResponse_When_GetZen_Then_ShouldReturnTheQuote()
    {
        // Arrange
        var sut = CreateClient(_ => Task.FromResult("Speak like a human."));

        // Act
        var result = await sut.GetZenAsync(CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        result.Value.Should().Be("Speak like a human.");
    }

    [Fact]
    public async Task Given_ErrorStatusFromProvider_When_GetZen_Then_ShouldReturnUnavailable()
    {
        // Arrange
        var exception = await ApiException.Create(
            new HttpRequestMessage(HttpMethod.Get, "https://api.github.com/zen"),
            HttpMethod.Get,
            new HttpResponseMessage(HttpStatusCode.InternalServerError),
            new RefitSettings());

        var sut = CreateClient(_ => throw exception);

        // Act
        var result = await sut.GetZenAsync(CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();

        result.Error.Type.Should().Be(ErrorType.Unavailable);
    }

    [Fact]
    public async Task Given_UnreachableProvider_When_GetZen_Then_ShouldReturnUnavailable()
    {
        // Arrange
        var sut = CreateClient(_ => throw new HttpRequestException("Connection refused."));

        // Act
        var result = await sut.GetZenAsync(CancellationToken.None);

        // Assert
        result.Error.Type.Should().Be(ErrorType.Unavailable);
    }

    [Fact]
    public async Task Given_ProviderTimeout_When_GetZen_Then_ShouldReturnUnavailable()
    {
        // Arrange
        var sut = CreateClient(_ => throw new TaskCanceledException("The request timed out."));

        // Act
        var result = await sut.GetZenAsync(CancellationToken.None);

        // Assert
        result.Error.Type.Should().Be(ErrorType.Unavailable);
    }

    [Fact]
    public async Task Given_CallerCancellation_When_GetZen_Then_ShouldPropagateTheCancellation()
    {
        // Arrange
        using var cancellation = new CancellationTokenSource();

        await cancellation.CancelAsync();

        var sut = CreateClient(cancellationToken => throw new TaskCanceledException(null, null, cancellationToken));

        // Act
        var act = () => sut.GetZenAsync(cancellation.Token);

        // Assert
        await act.Should().ThrowAsync<TaskCanceledException>();
    }

    private static ExternalQuoteClient CreateClient(Func<CancellationToken, Task<string>> response)
    {
        return new ExternalQuoteClient(new StubGitHubZenApi(response), NullLogger<ExternalQuoteClient>.Instance);
    }

    private sealed class StubGitHubZenApi : IGitHubZenApi
    {
        private readonly Func<CancellationToken, Task<string>> _response;

        public StubGitHubZenApi(Func<CancellationToken, Task<string>> response)
        {
            _response = response;
        }

        public Task<string> GetZenAsync(CancellationToken cancellationToken)
        {
            return _response(cancellationToken);
        }
    }
}
