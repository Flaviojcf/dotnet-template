using Company.SampleService.Application.Abstractions.Messaging;
using Company.SampleService.Infrastructure.Kafka.Messaging;
using Company.SampleService.Infrastructure.Kafka.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Company.SampleService.Infrastructure.Kafka.DependencyInjection;

public static class DependencyInjection
{
    public static IServiceCollection AddKafkaInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<KafkaSettings>()
            .Bind(configuration.GetSection(KafkaSettings.SectionName))
            .Validate(settings => !string.IsNullOrWhiteSpace(settings.BootstrapServers), "KafkaSettings:BootstrapServers must be configured.")
            .Validate(settings => !string.IsNullOrWhiteSpace(settings.TopicName), "KafkaSettings:TopicName must be configured.")
            .ValidateOnStart();

        services.AddSingleton<IMessagePublisher, KafkaMessagePublisher>();

        return services;
    }
}
