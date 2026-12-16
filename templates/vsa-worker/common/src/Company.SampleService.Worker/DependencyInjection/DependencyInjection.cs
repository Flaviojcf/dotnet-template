#if (useKafka)
using Company.SampleService.Application.Common.Settings;
using Company.SampleService.Worker.Health;
#endif
#if (useSerilog)
using Serilog;
#endif

namespace Company.SampleService.Worker.DependencyInjection;

public static class DependencyInjection
{
    public const string HealthPath = "/health";

    public static IServiceCollection AddWorkerHost(this IServiceCollection services, IConfiguration configuration)
    {
#if (useKafka)
        services.AddHealthChecks()
            .AddCheck<KafkaConsumerHealthCheck>("kafka-consumer");
#else
        services.AddHealthChecks();
#endif
#if (useSerilog)

        services.AddSerilog((serviceProvider, loggerConfiguration) => loggerConfiguration
            .ReadFrom.Configuration(configuration)
            .ReadFrom.Services(serviceProvider)
            .Enrich.FromLogContext());
#endif

        return services;
    }

    /// <summary>The worker serves only the health endpoint used by the cluster probes.</summary>
    public static WebApplication UseWorkerHost(this WebApplication app)
    {
        app.MapHealthChecks(HealthPath);

        return app;
    }
}
