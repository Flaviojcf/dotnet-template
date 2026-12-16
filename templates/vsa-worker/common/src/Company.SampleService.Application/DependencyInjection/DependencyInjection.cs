#if (useKafka)
using Company.SampleService.Application.Common.Kafka;
#endif
using Company.SampleService.Application.Common.Services;
#if (useKafka)
using Company.SampleService.Application.Common.Settings;
using Company.SampleService.Application.Features.SampleEvent;
#endif
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
#if (useKafka)
using Microsoft.Extensions.DependencyInjection.Extensions;
#endif

namespace Company.SampleService.Application.DependencyInjection;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration configuration)
    {
#if (useKafka)
        services.AddOptions<KafkaSettings>()
            .Bind(configuration.GetSection(KafkaSettings.SectionName))
            .ValidateDataAnnotations()
            .Validate(settings => !string.IsNullOrWhiteSpace(settings.Topics.SampleEvent), "KafkaSettings:Topics:SampleEvent is required.")
            .Validate(HasCompleteSaslCredentials, "KafkaSettings:SaslUsername and KafkaSettings:SaslPassword must be set together.")
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);

        services.AddSingleton<KafkaConsumerMonitor>();

        services.AddSingleton<IKafkaConsumerFactory, KafkaConsumerFactory>();

        services.AddScoped<IProcessSampleEventUseCase, ProcessSampleEventUseCase>();

        services.AddHostedService<SampleEventConsumer>();

#endif
        services.AddSingleton<ISampleNotificationService, SampleNotificationService>();

        return services;
    }
#if (useKafka)

    private static bool HasCompleteSaslCredentials(KafkaSettings settings)
    {
        return string.IsNullOrWhiteSpace(settings.SaslUsername) == string.IsNullOrWhiteSpace(settings.SaslPassword);
    }
#endif
}
