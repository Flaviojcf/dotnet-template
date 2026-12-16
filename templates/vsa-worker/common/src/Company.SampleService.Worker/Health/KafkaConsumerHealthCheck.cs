using Company.SampleService.Application.Common.Kafka;
using Company.SampleService.Application.Common.Settings;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace Company.SampleService.Worker.Health;

/// <summary>
/// Unhealthy when a Kafka consumer has not started, has stopped or has not polled within
/// <see cref="KafkaSettings.HeartbeatTimeoutSeconds"/> (stuck), so the probes restart the pod.
/// </summary>
public sealed class KafkaConsumerHealthCheck : IHealthCheck
{
    private readonly KafkaConsumerMonitor _monitor;
    private readonly TimeSpan _heartbeatTimeout;
    private readonly ILogger<KafkaConsumerHealthCheck> _logger;

    public KafkaConsumerHealthCheck(KafkaConsumerMonitor monitor, IOptions<KafkaSettings> settings, ILogger<KafkaConsumerHealthCheck> logger)
    {
        _monitor = monitor;

        _heartbeatTimeout = TimeSpan.FromSeconds(settings.Value.HeartbeatTimeoutSeconds);

        _logger = logger;
    }

    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var consumers = _monitor.Consumers;

        if (consumers.Count == 0)
        {
            return Task.FromResult(Unhealthy("none", "No Kafka consumer has started yet."));
        }

        foreach (var consumer in consumers)
        {
            if (consumer.State == KafkaConsumerState.Stopped)
            {
                return Task.FromResult(Unhealthy(consumer.Consumer, "Kafka consumer stopped."));
            }

            if (_monitor.SinceLastHeartbeat(consumer) > _heartbeatTimeout)
            {
                return Task.FromResult(Unhealthy(consumer.Consumer, "Kafka consumer stalled: no poll within the heartbeat timeout."));
            }
        }

        return Task.FromResult(HealthCheckResult.Healthy($"{consumers.Count} Kafka consumer(s) polling."));
    }

    private HealthCheckResult Unhealthy(string consumer, string reason)
    {
        _logger.LogKafkaConsumerUnhealthy(consumer, reason);

        return HealthCheckResult.Unhealthy(reason);
    }
}
