using System.Text.Json;
using Company.SampleService.Application.Abstractions.Messaging;
using Company.SampleService.Application.UseCases.Items.CreateItem;
using Confluent.Kafka;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace Company.SampleService.IntegratedTests.Infrastructure.Kafka;

public sealed class KafkaMessagePublisherTests : IClassFixture<KafkaFixture>
{
    private static readonly TimeSpan ConsumeTimeout = TimeSpan.FromSeconds(30);

    private readonly KafkaFixture _fixture;

    public KafkaMessagePublisherTests(KafkaFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Given_ItemCreatedMessage_When_PublishAsync_Then_ShouldArriveAtTheTopic()
    {
        // Arrange
        var publisher = _fixture.Services.GetRequiredService<IMessagePublisher>();

        var message = new ItemCreatedMessage(Guid.NewGuid(), "Notebook", 4500.50m, DateTime.UtcNow);

        // Act
        await publisher.PublishAsync(message, CancellationToken.None);

        // Assert
        var received = ConsumeMessage(message.Id);

        received.Should().Be(message);
    }

    [Fact]
    public async Task Given_MessageAboveTheProducerSizeLimit_When_PublishAsync_Then_ShouldThrowProduceException()
    {
        // Arrange
        var publisher = _fixture.Services.GetRequiredService<IMessagePublisher>();

        var message = new ItemCreatedMessage(Guid.NewGuid(), new string('x', 2_000_000), 1m, DateTime.UtcNow);

        // Act
        var act = async () => await publisher.PublishAsync(message, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ProduceException<Null, string>>();
    }

    private ItemCreatedMessage? ConsumeMessage(Guid messageId)
    {
        var config = new ConsumerConfig
        {
            BootstrapServers = _fixture.BootstrapServers,
            GroupId = $"integration-tests-{Guid.NewGuid():N}",
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false
        };

        using var consumer = new ConsumerBuilder<Ignore, string>(config).Build();

        consumer.Subscribe(_fixture.TopicName);

        try
        {
            return ReadUntilFound(consumer, messageId);
        }
        finally
        {
            consumer.Close();
        }
    }

    private static ItemCreatedMessage? ReadUntilFound(IConsumer<Ignore, string> consumer, Guid messageId)
    {
        var deadline = DateTime.UtcNow + ConsumeTimeout;

        while (DateTime.UtcNow < deadline)
        {
            var result = consumer.Consume(ConsumeTimeout);

            if (result is null)
            {
                return null;
            }

            var message = JsonSerializer.Deserialize<ItemCreatedMessage>(result.Message.Value);

            if (message?.Id == messageId)
            {
                return message;
            }
        }

        return null;
    }
}
