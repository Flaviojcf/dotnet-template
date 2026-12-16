using System.Net;
using Company.SampleService.IntegratedTests.Configurations;
using FluentAssertions;

namespace Company.SampleService.IntegratedTests.Health;

public sealed class HealthEndpointTests : IClassFixture<CustomWebApplicationFactory>
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

    private readonly HttpClient _client;

    public HealthEndpointTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Given_RunningWorker_When_GetHealth_Then_ReturnsHealthy()
    {
        // Act
        var response = await GetHealthWhenReadyAsync();

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        (await response.Content.ReadAsStringAsync()).Should().Be("Healthy");
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/swagger")]
    [InlineData("/metrics")]
    public async Task Given_RunningWorker_When_GetAnyOtherPath_Then_ReturnsNotFound(string path)
    {
        // Act
        var response = await _client.GetAsync(path);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    /// <summary>The consumer starts in the background, so /health turns healthy a moment after startup.</summary>
    private async Task<HttpResponseMessage> GetHealthWhenReadyAsync()
    {
        using var timeout = new CancellationTokenSource(Timeout);

        var response = await _client.GetAsync("/health", timeout.Token);

        while (response.StatusCode != HttpStatusCode.OK)
        {
            await Task.Delay(50, timeout.Token);

            response = await _client.GetAsync("/health", timeout.Token);
        }

        return response;
    }
}
