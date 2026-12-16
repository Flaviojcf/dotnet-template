using Company.SampleService.Domain.Abstractions;
using Company.SampleService.Domain.Items;
using Company.SampleService.Infrastructure.MongoDb.HealthChecks;
using Company.SampleService.Infrastructure.MongoDb.Persistence;
using Company.SampleService.Infrastructure.MongoDb.Persistence.Repositories;
using Company.SampleService.Infrastructure.MongoDb.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;

namespace Company.SampleService.Infrastructure.MongoDb.DependencyInjection;

public static class DependencyInjection
{
    public static IServiceCollection AddMongoDbInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<MongoDbSettings>()
            .Bind(configuration.GetSection(MongoDbSettings.SectionName))
            .Validate(settings => !string.IsNullOrWhiteSpace(settings.ConnectionString), "MongoDb:ConnectionString must be configured.")
            .Validate(settings => !string.IsNullOrWhiteSpace(settings.DatabaseName), "MongoDb:DatabaseName must be configured.")
            .ValidateOnStart();

        // The driver no longer picks a Guid format by default: store Guids as the standard UUID subtype.
        BsonSerializer.TryRegisterSerializer(new GuidSerializer(GuidRepresentation.Standard));

        services.AddSingleton<IMongoClient>(CreateClient);

        services.AddSingleton(CreateDatabase);

        services.AddSingleton<MongoDbContext>();

        services.AddScoped<IItemRepository, ItemRepository>();

        services.AddScoped<IUnitOfWork, MongoUnitOfWork>();

        services.AddHealthChecks().AddCheck<MongoDbHealthCheck>("mongodb");

        return services;
    }

    private static MongoClient CreateClient(IServiceProvider serviceProvider)
    {
        var settings = serviceProvider.GetRequiredService<IOptions<MongoDbSettings>>().Value;

        return new MongoClient(settings.ConnectionString);
    }

    private static IMongoDatabase CreateDatabase(IServiceProvider serviceProvider)
    {
        var settings = serviceProvider.GetRequiredService<IOptions<MongoDbSettings>>().Value;

        return serviceProvider.GetRequiredService<IMongoClient>().GetDatabase(settings.DatabaseName);
    }
}
