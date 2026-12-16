using Company.SampleService.Application.Common.Kafka;
using Company.SampleService.Application.Common.Settings;
using Company.SampleService.UnitTests.TestDoubles;
using Company.SampleService.Worker.Health;
using FluentAssertions;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Company.SampleService.UnitTests.Worker.Health;

public sealed class KafkaConsumerHealthCheckTests
{
    private readonly ManualTimeProvider _clock = new();

    private readonly KafkaConsumerMonitor _monitor;

    public KafkaConsumerHealthCheckTests()
    {
        _monitor = new KafkaConsumerMonitor(_clock);
    }

    [Fact]
    public async Task Given_PollingConsumer_When_Checked_Then_IsHealthy()
    {
        // Arrange
        _monitor.MarkRunning("SampleEventConsumer");

        _clock.Advance(TimeSpan.FromSeconds(59));

        // Act
        var result = await CheckAsync();

        // Assert
        result.Status.Should().Be(HealthStatus.Healthy);
    }

    [Fact]
    public async Task Given_NoConsumerStarted_When_Checked_Then_IsUnhealthy()
    {
        // Act
        var result = await CheckAsync();

        // Assert
        result.Status.Should().Be(HealthStatus.Unhealthy);
    }

    [Fact]
    public async Task Given_StoppedConsumer_When_Checked_Then_IsUnhealthy()
    {
        // Arrange
        _monitor.MarkRunning("SampleEventConsumer");

        _monitor.MarkStopped("SampleEventConsumer");

        // Act
        var result = await CheckAsync();

        // Assert
        result.Status.Should().Be(HealthStatus.Unhealthy);

        result.Description.Should().Contain("stopped");
    }

    [Fact]
    public async Task Given_StalledConsumer_When_Checked_Then_IsUnhealthy()
    {
        // Arrange
        _monitor.MarkRunning("SampleEventConsumer");

        _clock.Advance(TimeSpan.FromSeconds(61));

        // Act
        var result = await CheckAsync();

        // Assert
        result.Status.Should().Be(HealthStatus.Unhealthy);

        result.Description.Should().Contain("stalled");
    }

    private Task<HealthCheckResult> CheckAsync()
    {
        var settings = Options.Create(new KafkaSettings { HeartbeatTimeoutSeconds = 60 });

        var healthCheck = new KafkaConsumerHealthCheck(_monitor, settings, NullLogger<KafkaConsumerHealthCheck>.Instance);

        return healthCheck.CheckHealthAsync(new HealthCheckContext());
    }
}
