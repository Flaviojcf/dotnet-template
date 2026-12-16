using Company.SampleService.Infrastructure.MongoDb.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.MongoDb;

namespace Company.SampleService.IntegratedTests.Infrastructure.MongoDb;

/// <summary>
/// Real MongoDB in a container (Testcontainers), shared by the tests of one class. The services come
/// from AddMongoDbInfrastructure, the same registration the API uses.
/// </summary>
public sealed class MongoDbFixture : IAsyncLifetime
{
    private const string Image = "mongo:7";

    private readonly MongoDbContainer _container = new MongoDbBuilder(Image).Build();

    private ServiceProvider? _services;

    public IServiceProvider Services => _services ?? throw new InvalidOperationException("The MongoDB fixture is not initialized.");

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["MongoDb:ConnectionString"] = _container.GetConnectionString(),
                ["MongoDb:DatabaseName"] = "integration_tests"
            })
            .Build();

        var services = new ServiceCollection();

        services.AddLogging();

        services.AddMongoDbInfrastructure(configuration);

        _services = services.BuildServiceProvider(validateScopes: true);
    }

    public async Task DisposeAsync()
    {
        if (_services is not null)
        {
            await _services.DisposeAsync();
        }

        await _container.DisposeAsync();
    }
}
