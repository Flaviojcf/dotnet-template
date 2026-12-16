using Company.SampleService.Infrastructure.SqlServer.DependencyInjection;
using Company.SampleService.Infrastructure.SqlServer.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.MsSql;

namespace Company.SampleService.IntegratedTests.Infrastructure.SqlServer;

/// <summary>
/// Real SQL Server in a container (Testcontainers), shared by the tests of one class. The services come
/// from AddSqlServerInfrastructure, the same registration the API uses.
/// </summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    private const string Image = "mcr.microsoft.com/mssql/server:2022-latest";

    private readonly MsSqlContainer _container = new MsSqlBuilder(Image).Build();

    private ServiceProvider? _services;

    public IServiceProvider Services => _services ?? throw new InvalidOperationException("The SQL Server fixture is not initialized.");

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:SqlServer"] = _container.GetConnectionString()
            })
            .Build();

        var services = new ServiceCollection();

        services.AddLogging();

        services.AddSqlServerInfrastructure(configuration);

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
