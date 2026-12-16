using System.Collections.Concurrent;

namespace Company.SampleService.Application.Common.Kafka;

/// <summary>
/// Liveness of every Kafka consumer of the process: each poll records a heartbeat, so a consumer
/// that stopped or got stuck can be told apart from one that is just waiting for messages.
/// </summary>
public sealed class KafkaConsumerMonitor
{
    private readonly ConcurrentDictionary<string, KafkaConsumerStatus> _consumers = new();
    private readonly TimeProvider _timeProvider;

    public KafkaConsumerMonitor(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
    }

    public IReadOnlyCollection<KafkaConsumerStatus> Consumers => [.. _consumers.Values];

    public void MarkRunning(string consumer)
    {
        _consumers[consumer] = new KafkaConsumerStatus(consumer, KafkaConsumerState.Running, _timeProvider.GetUtcNow());
    }

    public void Beat(string consumer)
    {
        _consumers.AddOrUpdate(
            consumer,
            name => new KafkaConsumerStatus(name, KafkaConsumerState.Running, _timeProvider.GetUtcNow()),
            (_, status) => status with { LastHeartbeat = _timeProvider.GetUtcNow() });
    }

    public void MarkStopped(string consumer)
    {
        _consumers[consumer] = new KafkaConsumerStatus(consumer, KafkaConsumerState.Stopped, _timeProvider.GetUtcNow());
    }

    public TimeSpan SinceLastHeartbeat(KafkaConsumerStatus status)
    {
        return _timeProvider.GetUtcNow() - status.LastHeartbeat;
    }
}

public sealed record KafkaConsumerStatus(string Consumer, KafkaConsumerState State, DateTimeOffset LastHeartbeat);

public enum KafkaConsumerState
{
    Running,
    Stopped
}
