using System.Text.Json;
using Confluent.Kafka;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Company.SampleService.Application.Common.Kafka;

/// <summary>
/// Polls one topic, deserializes each message as <typeparamref name="TEvent"/> and commits the
/// offset only after <see cref="ProcessEventAsync"/> succeeds. Every poll is reported to the
/// <see cref="KafkaConsumerMonitor"/>, which backs the /health endpoint.
/// </summary>
public abstract class BaseKafkaConsumer<TEvent> : BackgroundService where TEvent : class
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IKafkaConsumerFactory _consumerFactory;
    private readonly KafkaConsumerMonitor _monitor;
    private readonly ILogger _logger;
    private readonly string _topic;
    private readonly TimeSpan _pollTimeout;
    private readonly string _name;

    protected BaseKafkaConsumer(
        IKafkaConsumerFactory consumerFactory,
        KafkaConsumerMonitor monitor,
        ILogger logger,
        string topic,
        int consumerTimeoutMs)
    {
        _consumerFactory = consumerFactory;

        _monitor = monitor;

        _logger = logger;

        _topic = topic;

        _pollTimeout = TimeSpan.FromMilliseconds(consumerTimeoutMs);

        _name = GetType().Name;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var consumer = _consumerFactory.Create();

        consumer.Subscribe(_topic);

        _monitor.MarkRunning(_name);

        _logger.LogKafkaConsumerStarted(_name, _topic);

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                _monitor.Beat(_name);

                await ConsumeNextAsync(consumer, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Shutdown while processing: the uncommitted message is delivered again on the next start.
        }
        finally
        {
            _monitor.MarkStopped(_name);

            consumer.Close();

            _logger.LogKafkaConsumerStopped(_name, _topic);
        }
    }

    protected abstract Task ProcessEventAsync(TEvent @event, CancellationToken cancellationToken);

    private async Task ConsumeNextAsync(IConsumer<string, string> consumer, CancellationToken cancellationToken)
    {
        ConsumeResult<string, string>? consumeResult;

        try
        {
            consumeResult = consumer.Consume(_pollTimeout);
        }
        catch (ConsumeException exception)
        {
            _logger.LogKafkaConsumeFailed(exception, _topic, exception.Error.Code.ToString());

            return;
        }

        if (consumeResult?.Message?.Value is null)
        {
            return;
        }

        var @event = Deserialize(consumeResult.Message.Value);

        if (@event is null)
        {
            _logger.LogKafkaMessageIgnored(_topic, consumeResult.Partition.Value, consumeResult.Offset.Value);

            consumer.Commit(consumeResult);

            return;
        }

        await ProcessEventAsync(@event, cancellationToken);

        consumer.Commit(consumeResult);

        _logger.LogKafkaMessageCommitted(_topic, consumeResult.Partition.Value, consumeResult.Offset.Value);
    }

    private static TEvent? Deserialize(string value)
    {
        try
        {
            return JsonSerializer.Deserialize<TEvent>(value, JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
