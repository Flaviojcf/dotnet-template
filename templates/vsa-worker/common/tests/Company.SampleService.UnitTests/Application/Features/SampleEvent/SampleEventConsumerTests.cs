using Company.SampleService.Application.Common.Kafka;
using Company.SampleService.Application.Common.Settings;
using Company.SampleService.Application.Features.SampleEvent;
using Company.SampleService.UnitTests.TestDoubles;
using Confluent.Kafka;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using SampleEventMessage = Company.SampleService.Application.Features.SampleEvent.SampleEvent;

namespace Company.SampleService.UnitTests.Application.Features.SampleEvent;

public sealed class SampleEventConsumerTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private readonly FakeKafkaConsumer _kafka = new();

    private readonly IProcessSampleEventUseCase _useCase = Substitute.For<IProcessSampleEventUseCase>();

    private readonly KafkaConsumerMonitor _monitor = new(TimeProvider.System);

    [Fact]
    public async Task Given_ValidMessage_When_Consumed_Then_ProcessesAndCommits()
    {
        // Arrange
        var eventId = Guid.NewGuid();

        _useCase.ExecuteAsync(Arg.Any<SampleEventMessage>(), Arg.Any<CancellationToken>()).Returns(true);

        _kafka.Enqueue($$"""{"id":"{{eventId}}","recipient":"user@example.com","message":"hello","occurredAt":"2026-01-01T00:00:00Z"}""");

        using var consumer = CreateConsumer();

        // Act
        await consumer.StartAsync(CancellationToken.None);

        await WaitUntilAsync(() => _kafka.Consumer.ReceivedCalls().Any(call => call.GetMethodInfo().Name == nameof(IConsumer<string, string>.Commit)));

        await consumer.StopAsync(CancellationToken.None);

        // Assert
        await _useCase.Received(1).ExecuteAsync(
            Arg.Is<SampleEventMessage>(sampleEvent => sampleEvent.Id == eventId),
            Arg.Any<CancellationToken>());

        _kafka.Consumer.Received(1).Subscribe("sample-event");
    }

    [Fact]
    public async Task Given_InvalidJson_When_Consumed_Then_CommitsWithoutProcessing()
    {
        // Arrange
        _kafka.Enqueue("not-json");

        using var consumer = CreateConsumer();

        // Act
        await consumer.StartAsync(CancellationToken.None);

        await WaitUntilAsync(() => _kafka.Consumer.ReceivedCalls().Any(call => call.GetMethodInfo().Name == nameof(IConsumer<string, string>.Commit)));

        await consumer.StopAsync(CancellationToken.None);

        // Assert
        await _useCase.DidNotReceiveWithAnyArgs().ExecuteAsync(default!, default);
    }

    [Fact]
    public async Task Given_ConsumeError_When_Polling_Then_KeepsConsuming()
    {
        // Arrange
        _useCase.ExecuteAsync(Arg.Any<SampleEventMessage>(), Arg.Any<CancellationToken>()).Returns(true);

        _kafka.EnqueueFailure();

        _kafka.Enqueue($$"""{"id":"{{Guid.NewGuid()}}","recipient":"user@example.com","message":"hello"}""");

        using var consumer = CreateConsumer();

        // Act
        await consumer.StartAsync(CancellationToken.None);

        await WaitUntilAsync(() => _useCase.ReceivedCalls().Any());

        await consumer.StopAsync(CancellationToken.None);

        // Assert
        _useCase.ReceivedCalls().Should().ContainSingle();
    }

    [Fact]
    public async Task Given_RunningConsumer_When_Stopped_Then_ReportsStoppedAndClosesTheConsumer()
    {
        // Arrange
        using var consumer = CreateConsumer();

        await consumer.StartAsync(CancellationToken.None);

        await WaitUntilAsync(() => _monitor.Consumers.Count > 0);

        // Act
        await consumer.StopAsync(CancellationToken.None);

        // Assert
        _monitor.Consumers.Should().ContainSingle().Which.State.Should().Be(KafkaConsumerState.Stopped);

        _kafka.Consumer.Received(1).Close();
    }

    private SampleEventConsumer CreateConsumer()
    {
        var services = new ServiceCollection();

        services.AddScoped(_ => _useCase);

        var settings = Options.Create(new KafkaSettings
        {
            BootstrapServers = "localhost:9092",
            GroupId = "group",
            ConsumerTimeoutMs = 10,
            Topics = new KafkaTopics { SampleEvent = "sample-event" }
        });

        return new SampleEventConsumer(
            _kafka,
            _monitor,
            settings,
            services.BuildServiceProvider().GetRequiredService<IServiceScopeFactory>(),
            NullLogger<SampleEventConsumer>.Instance);
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        using var timeout = new CancellationTokenSource(Timeout);

        while (!condition())
        {
            await Task.Delay(10, timeout.Token);
        }
    }
}
