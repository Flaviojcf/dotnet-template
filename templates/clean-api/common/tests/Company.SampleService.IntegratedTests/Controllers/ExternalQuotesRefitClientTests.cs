using System.Net;
using System.Net.Http.Json;
using Company.SampleService.Application.UseCases.ExternalQuotes.GetZenQuote;
using Company.SampleService.IntegratedTests.Configurations;
using Company.SampleService.WebApi.Models;
using FluentAssertions;

namespace Company.SampleService.IntegratedTests.Controllers;

/// <summary>Goes through the real AddRefitClient registration, catching Refit setup errors that unit tests miss.</summary>
public sealed class ExternalQuotesRefitClientTests : IClassFixture<RealExternalQuoteClientWebApplicationFactory>
{
    private readonly RealExternalQuoteClientWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public ExternalQuotesRefitClientTests(RealExternalQuoteClientWebApplicationFactory factory)
    {
        _factory = factory;

        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Given_ProviderAnswers_When_GetZenIsCalled_Then_ShouldReturnTheQuoteFromTheRefitClient()
    {
        // Arrange
        _factory.ExternalHttp.StatusCode = HttpStatusCode.OK;

        _factory.ExternalHttp.Content = "Mind your words, they are important.";

        // Act
        var response = await _client.GetAsync("/api/v1/externalquotes/zen");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var payload = await response.Content.ReadFromJsonAsync<ApiResponse<GetZenQuoteResponse>>();

        payload!.Data!.Quote.Should().Be("Mind your words, they are important.");

        _factory.ExternalHttp.RequestedUris.Should().Contain(uri => uri!.AbsolutePath == "/zen");
    }

    [Fact]
    public async Task Given_ProviderFails_When_GetZenIsCalled_Then_ShouldReturnServiceUnavailable()
    {
        // Arrange
        _factory.ExternalHttp.StatusCode = HttpStatusCode.BadGateway;

        // Act
        var response = await _client.GetAsync("/api/v1/externalquotes/zen");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
    }
}
