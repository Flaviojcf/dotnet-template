using System.Net;
using System.Net.Http.Json;
using Company.SampleService.Application.UseCases.ExternalQuotes.GetZenQuote;
using Company.SampleService.IntegratedTests.Configurations;
using Company.SampleService.WebApi.Models;
using FluentAssertions;

namespace Company.SampleService.IntegratedTests.Controllers;

public sealed class ExternalQuotesControllerTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public ExternalQuotesControllerTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;

        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Given_AvailableService_When_GetZenIsCalled_Then_ShouldReturnTheQuote()
    {
        // Arrange
        _factory.ExternalQuoteClient.Failure = null;

        _factory.ExternalQuoteClient.IsUnavailable = false;

        _factory.ExternalQuoteClient.Quote = "Approachable is better than simple.";

        // Act
        var response = await _client.GetAsync("/api/v1/externalquotes/zen");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var payload = await response.Content.ReadFromJsonAsync<ApiResponse<GetZenQuoteResponse>>();

        payload!.Data!.Quote.Should().Be("Approachable is better than simple.");
    }

    [Fact]
    public async Task Given_UnavailableService_When_GetZenIsCalled_Then_ShouldReturnServiceUnavailable()
    {
        // Arrange
        _factory.ExternalQuoteClient.Failure = null;

        _factory.ExternalQuoteClient.IsUnavailable = true;

        // Act
        var response = await _client.GetAsync("/api/v1/externalquotes/zen");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
    }

    [Fact]
    public async Task Given_UnexpectedException_When_GetZenIsCalled_Then_ShouldReturnAGenericInternalError()
    {
        // Arrange
        _factory.ExternalQuoteClient.Failure = new InvalidOperationException("Sensitive internal detail.");

        // Act
        var response = await _client.GetAsync("/api/v1/externalquotes/zen");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);

        var payload = await response.Content.ReadFromJsonAsync<ApiResponse<string>>();

        payload!.Message.Should().Be("An unexpected error occurred.");

        _factory.ExternalQuoteClient.Failure = null;
    }
}
