using Company.SampleService.Domain.Abstractions;
using Company.SampleService.Domain.Items;
using Company.SampleService.Infrastructure.PostgreSql.Persistence;
using Company.SampleService.Infrastructure.PostgreSql.Persistence.Repositories;
using Company.SampleService.Infrastructure.PostgreSql.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Company.SampleService.Infrastructure.PostgreSql.DependencyInjection;

public static class DependencyInjection
{
    public static IServiceCollection AddPostgreSqlInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<PostgreSqlConnectionStrings>()
            .Bind(configuration.GetSection(PostgreSqlConnectionStrings.SectionName))
            .Validate(connectionStrings => !string.IsNullOrWhiteSpace(connectionStrings.PostgreSql), "ConnectionStrings:PostgreSql must be configured.")
            .ValidateOnStart();

        services.AddDbContext<CleanApiDbContext>((serviceProvider, options) =>
            options.UseNpgsql(serviceProvider.GetRequiredService<IOptions<PostgreSqlConnectionStrings>>().Value.PostgreSql));

        services.AddScoped<IItemRepository, ItemRepository>();

        services.AddScoped<IUnitOfWork>(serviceProvider => serviceProvider.GetRequiredService<CleanApiDbContext>());

        services.AddHealthChecks().AddDbContextCheck<CleanApiDbContext>("postgresql");

        return services;
    }
}
