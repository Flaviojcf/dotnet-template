using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Polly.Timeout;
using Refit;
using SmokeApp.Application.Features.Campaigns.CheckEligibility.Contracts;
using SmokeApp.Application.Features.Campaigns.CheckEligibility.Downstream;
using Xunit;

namespace DotnetTemplatePack.Tests;

public sealed class CampaignEligibilityClientTests
{
    [Theory]
    [InlineData("network", "CampaignEligibility.RequestFailed")]
    [InlineData("http-timeout", "CampaignEligibility.Timeout")]
    [InlineData("policy-timeout", "CampaignEligibility.Timeout")]
    public async Task Given_TransportFailure_When_CheckAsync_Then_ReturnsExpectedError(string failure, string errorCode)
    {
        // Exercise the real Refit implementation; mocking its interface misses exception wrapping.
        using var httpClient = CreateHttpClient(_ => FailAsync(failure));
        var client = CreateClient(httpClient);

        var result = await client.CheckAsync(CreateRequest(), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(errorCode, result.Error.Code);
    }

    [Fact]
    public async Task Given_CallerCancellation_When_CheckAsync_Then_ReturnsCanceled()
    {
        using var cancellation = new CancellationTokenSource();
        using var httpClient = CreateHttpClient(cancellationToken =>
        {
            cancellation.Cancel();
            return Task.FromCanceled<HttpResponseMessage>(cancellationToken);
        });
        var client = CreateClient(httpClient);

        var result = await client.CheckAsync(CreateRequest(), cancellation.Token);

        Assert.True(result.IsFailure);
        Assert.Equal("CampaignEligibility.Canceled", result.Error.Code);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task Given_UnsuccessfulResponse_When_CheckAsync_Then_ReturnsDownstreamError(HttpStatusCode statusCode)
    {
        using var httpClient = CreateHttpClient(_ => Task.FromResult(new HttpResponseMessage(statusCode)
        {
            Content = JsonContent.Create(new { message = "Controlled failure" })
        }));
        var client = CreateClient(httpClient);

        var result = await client.CheckAsync(CreateRequest(), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("CampaignEligibility.DownstreamUnsuccessful", result.Error.Code);
    }

    [Fact]
    public async Task Given_UnsuccessfulResponse_When_RefitExecutes_Then_ThrowsResponseException()
    {
        using var httpClient = CreateHttpClient(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
            Content = JsonContent.Create(new { message = "Controlled failure" })
        }));
        var api = RestService.For<ICampaignEligibilityApi>(httpClient);
        var request = CreateRequest();

        var exception = await Assert.ThrowsAsync<ApiException>(() => api.CheckEligibilityAsync(
            request.CampaignId, request.DonorDocument, request.Amount, CancellationToken.None));

        Assert.Equal(HttpStatusCode.BadRequest, exception.StatusCode);
    }

    [Fact]
    public async Task Given_SuccessfulResponse_When_CheckAsync_Then_ReturnsEligibility()
    {
        var request = CreateRequest();
        using var httpClient = CreateHttpClient(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new
            {
                request.CampaignId,
                request.DonorDocument,
                request.Amount,
                Eligible = true,
                Reason = "Approved"
            })
        }));
        var client = CreateClient(httpClient);

        var result = await client.CheckAsync(request, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(request.CampaignId, result.Value.CampaignId);
        Assert.True(result.Value.Eligible);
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

    private sealed class ControlledHandler(Func<CancellationToken, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var response = await send(cancellationToken);
            response.RequestMessage = request;
            return response;
        }
    }
}
