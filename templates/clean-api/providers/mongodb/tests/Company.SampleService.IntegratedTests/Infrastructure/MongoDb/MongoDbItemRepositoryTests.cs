using Company.SampleService.CommonTestsUtilities.Builders.Items;
using Company.SampleService.Domain.Abstractions;
using Company.SampleService.Domain.Items;
using Company.SampleService.Infrastructure.MongoDb.HealthChecks;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using MongoDB.Driver;

namespace Company.SampleService.IntegratedTests.Infrastructure.MongoDb;

public sealed class MongoDbItemRepositoryTests : IClassFixture<MongoDbFixture>
{
    private readonly MongoDbFixture _fixture;

    public MongoDbItemRepositoryTests(MongoDbFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Given_SavedItem_When_GetByIdAsync_Then_ShouldReturnThePersistedItem()
    {
        // Arrange
        var item = BuildItem();

        await SaveAsync(item);

        await using var scope = _fixture.Services.CreateAsyncScope();

        var repository = scope.ServiceProvider.GetRequiredService<IItemRepository>();

        // Act
        var found = await repository.GetByIdAsync(item.Id, CancellationToken.None);

        // Assert
        found.Should().NotBeNull();

        found!.Name.Should().Be(item.Name);

        found.Price.Should().Be(item.Price);

        found.CreatedAt.Should().BeCloseTo(item.CreatedAt, TimeSpan.FromMilliseconds(1));
    }

    [Fact]
    public async Task Given_UnknownId_When_GetByIdAsync_Then_ShouldReturnNull()
    {
        // Arrange
        await using var scope = _fixture.Services.CreateAsyncScope();

        var repository = scope.ServiceProvider.GetRequiredService<IItemRepository>();

        // Act
        var found = await repository.GetByIdAsync(Guid.NewGuid(), CancellationToken.None);

        // Assert
        found.Should().BeNull();
    }

    [Fact]
    public async Task Given_SavedItem_When_ExistsByNameAsync_Then_ShouldReturnTrue()
    {
        // Arrange
        var item = BuildItem();

        await SaveAsync(item);

        await using var scope = _fixture.Services.CreateAsyncScope();

        var repository = scope.ServiceProvider.GetRequiredService<IItemRepository>();

        // Act
        var exists = await repository.ExistsByNameAsync(item.Name, CancellationToken.None);

        // Assert
        exists.Should().BeTrue();
    }

    [Fact]
    public async Task Given_UnknownName_When_ExistsByNameAsync_Then_ShouldReturnFalse()
    {
        // Arrange
        await using var scope = _fixture.Services.CreateAsyncScope();

        var repository = scope.ServiceProvider.GetRequiredService<IItemRepository>();

        // Act
        var exists = await repository.ExistsByNameAsync(BuildItem().Name, CancellationToken.None);

        // Assert
        exists.Should().BeFalse();
    }

    [Fact]
    public async Task Given_RunningDatabase_When_HealthIsChecked_Then_ShouldBeHealthy()
    {
        // Arrange
        var healthChecks = _fixture.Services.GetRequiredService<HealthCheckService>();

        // Act
        var report = await healthChecks.CheckHealthAsync(CancellationToken.None);

        // Assert
        report.Status.Should().Be(HealthStatus.Healthy);
    }

    [Fact]
    public async Task Given_UnreachableServer_When_HealthIsChecked_Then_ShouldBeUnhealthy()
    {
        // Arrange
        var database = new MongoClient("mongodb://127.0.0.1:1/?serverSelectionTimeoutMS=500&connectTimeoutMS=500")
            .GetDatabase("unreachable");

        var healthCheck = new MongoDbHealthCheck(database);

        // Act
        var result = await healthCheck.CheckHealthAsync(new HealthCheckContext(), CancellationToken.None);

        // Assert
        result.Status.Should().Be(HealthStatus.Unhealthy);
    }

    private static Item BuildItem(string? name = null)
    {
        return new ItemBuilder().Build(name: name ?? $"Item {Guid.NewGuid():N}");
    }

    private async Task SaveAsync(Item item)
    {
        await using var scope = _fixture.Services.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<IItemRepository>().AddAsync(item, CancellationToken.None);

        await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(CancellationToken.None);
    }
}
