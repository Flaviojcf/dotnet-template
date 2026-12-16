using Confluent.Kafka;

namespace Company.SampleService.Application.Common.Kafka;

public interface IKafkaConsumerFactory
{
    IConsumer<string, string> Create();
}
