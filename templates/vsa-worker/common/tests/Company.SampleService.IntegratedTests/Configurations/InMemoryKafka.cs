using System.Collections.Concurrent;
using Company.SampleService.Application.Common.Kafka;
using Confluent.Kafka;
using NSubstitute;

namespace Company.SampleService.IntegratedTests.Configurations;

/// <summary>Stands in for the broker: published messages are returned by the consumer's polls.</summary>
public sealed class InMemoryKafka : IKafkaConsumerFactory
{
    private readonly ConcurrentQueue<ConsumeResult<string, string>> _pending = new();
    private long _offset;

    public InMemoryKafka()
    {
        Consumer = Substitute.For<IConsumer<string, string>>();

        Consumer.Consume(Arg.Any<TimeSpan>()).Returns(_ => Next());
    }

    public IConsumer<string, string> Consumer { get; }

    public IConsumer<string, string> Create()
    {
        return Consumer;
    }

    public void Publish(string value)
    {
        var offset = Interlocked.Increment(ref _offset);

        _pending.Enqueue(new ConsumeResult<string, string>
        {
            Topic = "sample-event",
            Partition = new Partition(0),
            Offset = new Offset(offset),
            Message = new Message<string, string> { Key = offset.ToString(), Value = value }
        });
    }

    private ConsumeResult<string, string>? Next()
    {
        if (_pending.TryDequeue(out var next))
        {
            return next;
        }

        Thread.Sleep(5);

        return null;
    }
}
