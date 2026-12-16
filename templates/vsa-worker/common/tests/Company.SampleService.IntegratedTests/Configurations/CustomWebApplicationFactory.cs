#if (useKafka)
using Company.SampleService.Application.Common.Kafka;
using Company.SampleService.Application.Common.Services;
#endif
using Company.SampleService.Worker;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
#if (useKafka)
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
#endif

namespace Company.SampleService.IntegratedTests.Configurations;

/// <summary>
/// Runs the real worker host (hosted consumers and the /health endpoint) in memory. Only the
/// edges are replaced: the Kafka broker and the outbound notification provider.
/// </summary>
public sealed class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
#if (useKafka)
    public InMemoryKafka Kafka { get; } = new();

    public RecordingNotificationService Notifications { get; } = new();

#endif
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Test");
#if (useKafka)

        builder.ConfigureTestServices(ReplaceEdges);
#endif
    }
#if (useKafka)

    private void ReplaceEdges(IServiceCollection services)
    {
        services.RemoveAll<IKafkaConsumerFactory>();

        services.AddSingleton<IKafkaConsumerFactory>(Kafka);

        services.RemoveAll<ISampleNotificationService>();

        services.AddSingleton<ISampleNotificationService>(Notifications);
    }
#endif
}
