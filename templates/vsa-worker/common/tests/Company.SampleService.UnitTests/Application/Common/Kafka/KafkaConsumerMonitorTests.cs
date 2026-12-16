using Company.SampleService.Application.Common.Kafka;
using Company.SampleService.UnitTests.TestDoubles;
using FluentAssertions;

namespace Company.SampleService.UnitTests.Application.Common.Kafka;

public sealed class KafkaConsumerMonitorTests
{
    [Fact]
    public void Given_RunningConsumer_When_Beat_Then_RefreshesTheHeartbeat()
    {
        // Arrange
        var clock = new ManualTimeProvider();

        var monitor = new KafkaConsumerMonitor(clock);

        monitor.MarkRunning("consumer");

        clock.Advance(TimeSpan.FromSeconds(30));

        // Act
        monitor.Beat("consumer");

        // Assert
        var status = monitor.Consumers.Should().ContainSingle().Subject;

        status.State.Should().Be(KafkaConsumerState.Running);

        monitor.SinceLastHeartbeat(status).Should().Be(TimeSpan.Zero);
    }

    [Fact]
    public void Given_RunningConsumer_When_MarkStopped_Then_ReportsStopped()
    {
        // Arrange
        var monitor = new KafkaConsumerMonitor(new ManualTimeProvider());

        monitor.Beat("consumer");

        // Act
        monitor.MarkStopped("consumer");

        // Assert
        monitor.Consumers.Should().ContainSingle().Which.State.Should().Be(KafkaConsumerState.Stopped);
    }
}
