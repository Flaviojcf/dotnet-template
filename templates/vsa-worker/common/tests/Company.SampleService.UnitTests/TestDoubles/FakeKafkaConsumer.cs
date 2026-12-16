using System.Collections.Concurrent;
using Company.SampleService.Application.Common.Kafka;
using Confluent.Kafka;
using NSubstitute;

namespace Company.SampleService.UnitTests.TestDoubles;

/// <summary>In-memory Kafka consumer: messages enqueued here are returned by <c>Consume</c>.</summary>
public sealed class FakeKafkaConsumer : IKafkaConsumerFactory
{
    private readonly ConcurrentQueue<Func<ConsumeResult<string, string>>> _pending = new();
    private long _offset;

    public FakeKafkaConsumer()
    {
        Consumer = Substitute.For<IConsumer<string, string>>();

        Consumer.Consume(Arg.Any<TimeSpan>()).Returns(_ => Next());
    }

    public IConsumer<string, string> Consumer { get; }

    public IConsumer<string, string> Create()
    {
        return Consumer;
    }

    public void Enqueue(string value)
    {
        var offset = Interlocked.Increment(ref _offset);

        _pending.Enqueue(() => new ConsumeResult<string, string>
        {
            Topic = "sample-event",
            Partition = new Partition(0),
            Offset = new Offset(offset),
            Message = new Message<string, string> { Key = offset.ToString(), Value = value }
        });
    }

    public void EnqueueFailure()
    {
        _pending.Enqueue(() => throw new ConsumeException(new ConsumeResult<byte[], byte[]>(), new Error(ErrorCode.Local_Transport)));
    }

    private ConsumeResult<string, string>? Next()
    {
        if (_pending.TryDequeue(out var next))
        {
            return next();
        }

        Thread.Sleep(5);

        return null;
    }
}
