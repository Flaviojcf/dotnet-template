namespace Company.SampleService.Infrastructure.Kafka.Settings;

public sealed class KafkaSettings
{
    public const string SectionName = "KafkaSettings";

    public string BootstrapServers { get; set; } = string.Empty;

    public string TopicName { get; set; } = string.Empty;
}
