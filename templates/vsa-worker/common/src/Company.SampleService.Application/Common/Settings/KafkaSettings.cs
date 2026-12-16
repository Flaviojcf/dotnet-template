using System.ComponentModel.DataAnnotations;
using Confluent.Kafka;

namespace Company.SampleService.Application.Common.Settings;

public sealed class KafkaSettings
{
    public const string SectionName = "KafkaSettings";

    [Required]
    public string BootstrapServers { get; init; } = string.Empty;

    [Required]
    public string GroupId { get; init; } = string.Empty;

    [Range(10, 10000)]
    public int ConsumerTimeoutMs { get; init; } = 100;

    /// <summary>Time without a poll after which the consumer is reported unhealthy (stalled).</summary>
    [Range(5, 3600)]
    public int HeartbeatTimeoutSeconds { get; init; } = 60;

    public SecurityProtocol? SecurityProtocol { get; init; }

    public SaslMechanism? SaslMechanism { get; init; }

    public string? SaslUsername { get; init; }

    public string? SaslPassword { get; init; }

    public KafkaTopics Topics { get; init; } = new();
}

public sealed class KafkaTopics
{
    public string SampleEvent { get; init; } = string.Empty;
}
