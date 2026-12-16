using System.Text.Json;
using Company.SampleService.Application.Abstractions.Messaging;
using Company.SampleService.Infrastructure.Kafka.Settings;
using Confluent.Kafka;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Company.SampleService.Infrastructure.Kafka.Messaging;

/// <summary>Singleton: one producer (and its connections) shared by every request.</summary>
public sealed class KafkaMessagePublisher : IMessagePublisher, IDisposable
{
    private readonly KafkaSettings _settings;
    private readonly IProducer<Null, string> _producer;
    private readonly ILogger<KafkaMessagePublisher> _logger;

    public KafkaMessagePublisher(IOptions<KafkaSettings> options, ILogger<KafkaMessagePublisher> logger)
    {
        _settings = options.Value;

        _logger = logger;

        var config = new ProducerConfig
        {
            BootstrapServers = _settings.BootstrapServers,
            Acks = Acks.All
        };

        _producer = new ProducerBuilder<Null, string>(config).Build();
    }

    public async Task PublishAsync<TMessage>(TMessage message, CancellationToken cancellationToken = default)
    {
        var messageType = typeof(TMessage).Name;

        var payload = JsonSerializer.Serialize(message);

        try
        {
            var delivery = await _producer.ProduceAsync(_settings.TopicName, new Message<Null, string> { Value = payload }, cancellationToken);

            _logger.LogMessagePublished(messageType, delivery.Topic, delivery.Partition.Value, delivery.Offset.Value);
        }
        catch (ProduceException<Null, string> exception)
        {
            // The exception goes up and is logged once by the global handler; here only the Kafka context.
            _logger.LogMessagePublishFailed(messageType, _settings.TopicName, exception.Error.Code.ToString(), exception.Error.Reason);

            throw;
        }
    }

    public void Dispose()
    {
        _producer.Flush(TimeSpan.FromSeconds(5));

        _producer.Dispose();
    }
}
