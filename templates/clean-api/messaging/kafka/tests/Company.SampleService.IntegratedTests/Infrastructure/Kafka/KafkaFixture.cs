using Company.SampleService.Infrastructure.Kafka.DependencyInjection;
using Confluent.Kafka;
using Confluent.Kafka.Admin;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.Kafka;

namespace Company.SampleService.IntegratedTests.Infrastructure.Kafka;

/// <summary>
/// Real Kafka broker in a container (Testcontainers), shared by the tests of one class. The publisher
/// comes from AddKafkaInfrastructure, the same registration the API uses.
/// </summary>
public sealed class KafkaFixture : IAsyncLifetime
{
    private const string Image = "confluentinc/cp-kafka:7.5.0";

    private readonly KafkaContainer _container = new KafkaBuilder(Image).Build();

    private ServiceProvider? _services;

    public string TopicName { get; } = $"item-created-{Guid.NewGuid():N}";

    public string BootstrapServers => _container.GetBootstrapAddress();

    public IServiceProvider Services => _services ?? throw new InvalidOperationException("The Kafka fixture is not initialized.");

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        await CreateTopicAsync();

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["KafkaSettings:BootstrapServers"] = BootstrapServers,
                ["KafkaSettings:TopicName"] = TopicName
            })
            .Build();

        var services = new ServiceCollection();

        services.AddLogging();

        services.AddKafkaInfrastructure(configuration);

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

    private async Task CreateTopicAsync()
    {
        using var adminClient = new AdminClientBuilder(new AdminClientConfig { BootstrapServers = BootstrapServers }).Build();

        var topic = new TopicSpecification { Name = TopicName, NumPartitions = 1, ReplicationFactor = 1 };

        await adminClient.CreateTopicsAsync([topic]);
    }
}
