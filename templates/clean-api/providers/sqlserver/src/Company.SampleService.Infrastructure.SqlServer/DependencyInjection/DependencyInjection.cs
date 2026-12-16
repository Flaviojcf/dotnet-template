using Company.SampleService.Domain.Abstractions;
using Company.SampleService.Domain.Items;
using Company.SampleService.Infrastructure.SqlServer.Persistence;
using Company.SampleService.Infrastructure.SqlServer.Persistence.Repositories;
using Company.SampleService.Infrastructure.SqlServer.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Company.SampleService.Infrastructure.SqlServer.DependencyInjection;

public static class DependencyInjection
{
    public static IServiceCollection AddSqlServerInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<SqlServerConnectionStrings>()
            .Bind(configuration.GetSection(SqlServerConnectionStrings.SectionName))
            .Validate(connectionStrings => !string.IsNullOrWhiteSpace(connectionStrings.SqlServer), "ConnectionStrings:SqlServer must be configured.")
            .ValidateOnStart();

        services.AddDbContext<CleanApiDbContext>((serviceProvider, options) =>
            options.UseSqlServer(serviceProvider.GetRequiredService<IOptions<SqlServerConnectionStrings>>().Value.SqlServer));

        services.AddScoped<IItemRepository, ItemRepository>();

        services.AddScoped<IUnitOfWork>(serviceProvider => serviceProvider.GetRequiredService<CleanApiDbContext>());

        services.AddHealthChecks().AddDbContextCheck<CleanApiDbContext>("sqlserver");

        return services;
    }
}
