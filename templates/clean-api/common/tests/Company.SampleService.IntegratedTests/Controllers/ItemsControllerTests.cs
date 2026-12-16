using System.Net;
using System.Net.Http.Json;
#if (useSwagger)
using System.Text.Json;
#endif
using Company.SampleService.Application.UseCases.Items.CreateItem;
using Company.SampleService.Application.UseCases.Items.GetItemById;
using Company.SampleService.CommonTestsUtilities.Builders.Items;
using Company.SampleService.IntegratedTests.Configurations;
using Company.SampleService.WebApi.Models;
using FluentAssertions;

namespace Company.SampleService.IntegratedTests.Controllers;

public sealed class ItemsControllerTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public ItemsControllerTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Given_ValidRequest_When_PostIsCalled_Then_ShouldReturnCreated()
    {
        // Arrange
        var request = new CreateItemRequestBuilder().Build();

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/items", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var payload = await response.Content.ReadFromJsonAsync<ApiResponse<CreateItemResponse>>();

        payload!.Data!.Id.Should().NotBeEmpty();
    }

    [Fact]
    public async Task Given_InvalidPrice_When_PostIsCalled_Then_ShouldReturnBadRequest()
    {
        // Arrange
        var request = new CreateItemRequest("Notebook", 0);

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/items", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Given_CreatedItem_When_GetByIdIsCalled_Then_ShouldReturnTheItem()
    {
        // Arrange
        var request = new CreateItemRequestBuilder().Build();

        var created = await _client.PostAsJsonAsync("/api/v1/items", request);

        var createdItem = await created.Content.ReadFromJsonAsync<ApiResponse<CreateItemResponse>>();

        // Act
        var response = await _client.GetAsync($"/api/v1/items/{createdItem!.Data!.Id}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var payload = await response.Content.ReadFromJsonAsync<ApiResponse<GetItemByIdResponse>>();

        payload!.Data!.Name.Should().Be(request.Name);
    }

    [Fact]
    public async Task Given_UnknownItem_When_GetByIdIsCalled_Then_ShouldReturnNotFound()
    {
        // Act
        var response = await _client.GetAsync($"/api/v1/items/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
#if (useSwagger)

    [Fact]
    public async Task Given_UnsupportedApiVersion_When_PostItems_Then_ReturnsNotFound()
    {
        // Arrange
        var request = new CreateItemRequestBuilder().Build();

        // Act
        var response = await _client.PostAsJsonAsync("/api/v2/items", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Given_SwaggerEnabled_When_GetSwagger_Then_ContainsVersionedItemRoute()
    {
        // Act
        var response = await _client.GetAsync("/swagger/v1/swagger.json");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        var paths = document.RootElement.GetProperty("paths").EnumerateObject().Select(property => property.Name);

        paths.Should().Contain(path => string.Equals(path, "/api/v1/items", StringComparison.OrdinalIgnoreCase));
    }
#endif
}
