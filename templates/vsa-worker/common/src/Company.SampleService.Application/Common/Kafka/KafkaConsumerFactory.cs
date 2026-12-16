using Company.SampleService.Application.Common.Settings;
using Confluent.Kafka;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Company.SampleService.Application.Common.Kafka;

public sealed class KafkaConsumerFactory : IKafkaConsumerFactory
{
    private readonly KafkaSettings _settings;
    private readonly ILogger<KafkaConsumerFactory> _logger;

    public KafkaConsumerFactory(IOptions<KafkaSettings> settings, ILogger<KafkaConsumerFactory> logger)
    {
        _settings = settings.Value;

        _logger = logger;
    }

    public IConsumer<string, string> Create()
    {
        var config = CreateConfig(_settings);

        _logger.LogKafkaConsumerCreating(config.GroupId, config.BootstrapServers, (config.SecurityProtocol ?? SecurityProtocol.Plaintext).ToString());

        return new ConsumerBuilder<string, string>(config).Build();
    }

    public static ConsumerConfig CreateConfig(KafkaSettings settings)
    {
        var config = new ConsumerConfig
        {
            BootstrapServers = settings.BootstrapServers,
            GroupId = settings.GroupId,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false,
            SecurityProtocol = settings.SecurityProtocol
        };

        if (string.IsNullOrWhiteSpace(settings.SaslUsername))
        {
            return config;
        }

        config.SaslMechanism = settings.SaslMechanism ?? SaslMechanism.ScramSha512;

        config.SaslUsername = settings.SaslUsername;

        config.SaslPassword = settings.SaslPassword;

        return config;
    }
}
