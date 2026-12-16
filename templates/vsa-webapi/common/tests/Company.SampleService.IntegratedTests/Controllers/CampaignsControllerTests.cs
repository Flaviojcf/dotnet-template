using System.Net;
#if (useAuth)
using System.Net.Http.Headers;
#endif
using System.Net.Http.Json;
using Company.SampleService.Application.Features.Campaigns.CheckEligibility.Contracts;
using Company.SampleService.IntegratedTests.Configurations;
using Company.SampleService.WebApi.Models;
using FluentAssertions;

namespace Company.SampleService.IntegratedTests.Controllers;

public sealed class CampaignsControllerTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    private readonly HttpClient _client;

    public CampaignsControllerTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;

        _factory.CampaignApi.StatusCode = HttpStatusCode.OK;

        _factory.CampaignApi.Eligible = true;

        _client = factory.CreateClient();
#if (useAuth)

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "user-token");
#endif
    }

    [Fact]
    public async Task Given_ValidQuery_When_GetEligibility_Then_ReturnsTheCampaignApiAnswer()
    {
        // Arrange
        var campaignId = Guid.NewGuid();

        // Act
        var response = await _client.GetAsync($"/api/v1/campaigns/{campaignId}/eligibility?donorDocument=12345678900&amount=50");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var payload = await response.Content.ReadFromJsonAsync<ApiResponse<CheckCampaignEligibilityResponse>>();

        payload!.Success.Should().BeTrue();

        payload.Data!.CampaignId.Should().Be(campaignId);

        payload.Data.Eligible.Should().BeTrue();
    }

    [Fact]
    public async Task Given_InvalidAmount_When_GetEligibility_Then_ReturnsBadRequest()
    {
        // Act
        var response = await _client.GetAsync($"/api/v1/campaigns/{Guid.NewGuid()}/eligibility?donorDocument=12345678900&amount=0");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var payload = await response.Content.ReadFromJsonAsync<ApiResponse<CheckCampaignEligibilityResponse>>();

        payload!.Success.Should().BeFalse();

        payload.Error.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Given_CampaignApiFailure_When_GetEligibility_Then_ReturnsBadGateway()
    {
        // Arrange
        _factory.CampaignApi.StatusCode = HttpStatusCode.ServiceUnavailable;

        // Act
        var response = await _client.GetAsync($"/api/v1/campaigns/{Guid.NewGuid()}/eligibility?donorDocument=12345678900&amount=50");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadGateway);
    }
#if (useAuth)

    [Fact]
    public async Task Given_NoBearerToken_When_GetEligibility_Then_ReturnsUnauthorized()
    {
        // Arrange
        using var anonymous = _factory.CreateClient();

        // Act
        var response = await anonymous.GetAsync($"/api/v1/campaigns/{Guid.NewGuid()}/eligibility?donorDocument=12345678900&amount=50");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Given_BearerToken_When_GetEligibility_Then_ForwardsTheTokenToTheCampaignApi()
    {
        // Arrange
        var campaignId = Guid.NewGuid();

        // Act
        await _client.GetAsync($"/api/v1/campaigns/{campaignId}/eligibility?donorDocument=12345678900&amount=50");

        // Assert
        var forwarded = _factory.CampaignApi.Requests.Last(request => request.RequestUri!.AbsolutePath.Contains(campaignId.ToString()));

        forwarded.Headers.Authorization!.ToString().Should().Be("Bearer user-token");
    }
#endif

    [Fact]
    public async Task Given_RunningService_When_GetHealth_Then_ReturnsHealthy()
    {
        // Act
        var response = await _client.GetAsync("/health");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        (await response.Content.ReadAsStringAsync()).Should().Be("Healthy");
    }
#if (useSwagger)

    [Fact]
    public async Task Given_SwaggerEnabled_When_GetSwagger_Then_ContainsTheEligibilityRoute()
    {
        // Act
        var response = await _client.GetAsync("/swagger/v1/swagger.json");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        (await response.Content.ReadAsStringAsync()).Should().Contain("/api/v1/campaigns/{campaignId}/eligibility");
    }
#endif
}
