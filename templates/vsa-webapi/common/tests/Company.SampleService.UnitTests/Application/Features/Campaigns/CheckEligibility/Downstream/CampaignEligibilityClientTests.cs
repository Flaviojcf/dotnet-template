using System.Net;
using System.Net.Http.Json;
using Company.SampleService.Application.Features.Campaigns.CheckEligibility.Contracts;
using Company.SampleService.Application.Features.Campaigns.CheckEligibility.Downstream;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Polly.Timeout;
using Refit;

namespace Company.SampleService.UnitTests.Application.Features.Campaigns.CheckEligibility.Downstream;

public sealed class CampaignEligibilityClientTests
{
    [Theory]
    [InlineData("network", "CampaignEligibility.RequestFailed")]
    [InlineData("http-timeout", "CampaignEligibility.Timeout")]
    [InlineData("policy-timeout", "CampaignEligibility.Timeout")]
    public async Task Given_TransportFailure_When_CheckAsync_Then_ReturnsExpectedError(string failure, string errorCode)
    {
        // Arrange: exercise the real Refit implementation; mocking its interface misses exception wrapping.
        using var httpClient = CreateHttpClient(_ => FailAsync(failure));

        var client = CreateClient(httpClient);

        // Act
        var result = await client.CheckAsync(CreateRequest(), CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();

        result.Error.Code.Should().Be(errorCode);
    }

    [Fact]
    public async Task Given_CallerCancellation_When_CheckAsync_Then_ReturnsCanceled()
    {
        // Arrange
        using var cancellation = new CancellationTokenSource();

        using var httpClient = CreateHttpClient(cancellationToken => CancelAsync(cancellation, cancellationToken));

        var client = CreateClient(httpClient);

        // Act
        var result = await client.CheckAsync(CreateRequest(), cancellation.Token);

        // Assert
        result.IsFailure.Should().BeTrue();

        result.Error.Code.Should().Be("CampaignEligibility.Canceled");
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task Given_UnsuccessfulResponse_When_CheckAsync_Then_ReturnsDownstreamError(HttpStatusCode statusCode)
    {
        // Arrange
        using var httpClient = CreateHttpClient(_ => RespondAsync(statusCode, new { message = "Controlled failure" }));

        var client = CreateClient(httpClient);

        // Act
        var result = await client.CheckAsync(CreateRequest(), CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();

        result.Error.Code.Should().Be("CampaignEligibility.DownstreamUnsuccessful");
    }

    [Fact]
    public async Task Given_SuccessfulResponse_When_CheckAsync_Then_ReturnsEligibility()
    {
        // Arrange
        var request = CreateRequest();

        var body = new { request.CampaignId, request.DonorDocument, request.Amount, Eligible = true, Reason = "Approved" };

        using var httpClient = CreateHttpClient(_ => RespondAsync(HttpStatusCode.OK, body));

        var client = CreateClient(httpClient);

        // Act
        var result = await client.CheckAsync(request, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        result.Value.CampaignId.Should().Be(request.CampaignId);

        result.Value.Eligible.Should().BeTrue();

        result.Value.Reason.Should().Be("Approved");
    }

    [Fact]
    public async Task Given_UnexpectedException_When_CheckAsync_Then_ReturnsUnexpected()
    {
        // Arrange
        var api = Substitute.For<ICampaignEligibilityApi>();

        api.CheckEligibilityAsync(default, default!, default, default).ReturnsForAnyArgs(Task.FromException<CampaignEligibilityApiResponse>(new InvalidOperationException("Controlled unexpected failure")));

        var client = new CampaignEligibilityClient(api, NullLogger<CampaignEligibilityClient>.Instance);

        // Act
        var result = await client.CheckAsync(CreateRequest(), CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();

        result.Error.Code.Should().Be("CampaignEligibility.Unexpected");
    }

    private static CampaignEligibilityClient CreateClient(HttpClient httpClient)
    {
        var api = RestService.For<ICampaignEligibilityApi>(httpClient);

        return new CampaignEligibilityClient(api, NullLogger<CampaignEligibilityClient>.Instance);
    }

    private static HttpClient CreateHttpClient(Func<CancellationToken, Task<HttpResponseMessage>> send)
    {
        return new HttpClient(new ControlledHandler(send)) { BaseAddress = new Uri("https://example.invalid") };
    }

    private static CheckCampaignEligibilityRequest CreateRequest()
    {
        return new CheckCampaignEligibilityRequest(Guid.NewGuid(), "fixture", 10m);
    }

    private static Task<HttpResponseMessage> RespondAsync(HttpStatusCode statusCode, object body)
    {
        return Task.FromResult(new HttpResponseMessage(statusCode) { Content = JsonContent.Create(body) });
    }

    private static Task<HttpResponseMessage> CancelAsync(CancellationTokenSource cancellation, CancellationToken cancellationToken)
    {
        cancellation.Cancel();

        return Task.FromCanceled<HttpResponseMessage>(cancellationToken);
    }

    private static Task<HttpResponseMessage> FailAsync(string failure)
    {
        Exception exception = failure switch
        {
            "network" => new HttpRequestException("Controlled connection failure"),
            "http-timeout" => new TaskCanceledException("Controlled HTTP timeout"),
            "policy-timeout" => new TimeoutRejectedException("Controlled policy timeout"),
            _ => throw new ArgumentOutOfRangeException(nameof(failure))
        };

        return Task.FromException<HttpResponseMessage>(exception);
    }

    private sealed class ControlledHandler : HttpMessageHandler
    {
        private readonly Func<CancellationToken, Task<HttpResponseMessage>> _send;

        public ControlledHandler(Func<CancellationToken, Task<HttpResponseMessage>> send)
        {
            _send = send;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var response = await _send(cancellationToken);

            response.RequestMessage = request;

            return response;
        }
    }
}
