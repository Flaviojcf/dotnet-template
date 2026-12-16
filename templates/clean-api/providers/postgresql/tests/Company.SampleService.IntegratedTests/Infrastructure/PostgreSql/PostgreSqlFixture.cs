using Company.SampleService.Infrastructure.PostgreSql.DependencyInjection;
using Company.SampleService.Infrastructure.PostgreSql.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace Company.SampleService.IntegratedTests.Infrastructure.PostgreSql;

/// <summary>
/// Real PostgreSQL in a container (Testcontainers), shared by the tests of one class. The services come
/// from AddPostgreSqlInfrastructure, the same registration the API uses.
/// </summary>
public sealed class PostgreSqlFixture : IAsyncLifetime
{
    private const string Image = "postgres:16";

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder(Image).Build();

    private ServiceProvider? _services;

    public IServiceProvider Services => _services ?? throw new InvalidOperationException("The PostgreSQL fixture is not initialized.");

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:PostgreSql"] = _container.GetConnectionString()
            })
            .Build();

        var services = new ServiceCollection();

        services.AddLogging();

        services.AddPostgreSqlInfrastructure(configuration);

        _services = services.BuildServiceProvider(validateScopes: true);

        await using var scope = _services.CreateAsyncScope();

        var database = scope.ServiceProvider.GetRequiredService<CleanApiDbContext>().Database;

        // Applies the migrations once the project has them; until then the schema comes from the model.
        if (database.GetMigrations().Any())
        {
            await database.MigrateAsync();

            return;
        }

        await database.EnsureCreatedAsync();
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
