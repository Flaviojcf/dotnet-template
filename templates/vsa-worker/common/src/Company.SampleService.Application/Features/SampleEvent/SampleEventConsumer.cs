using Company.SampleService.Application.Common.Kafka;
using Company.SampleService.Application.Common.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Company.SampleService.Application.Features.SampleEvent;

/// <summary>Entry point of the slice: receives the event from Kafka and hands it to the use case.</summary>
public sealed class SampleEventConsumer : BaseKafkaConsumer<SampleEvent>
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<SampleEventConsumer> _logger;

    public SampleEventConsumer(
        IKafkaConsumerFactory consumerFactory,
        KafkaConsumerMonitor monitor,
        IOptions<KafkaSettings> kafkaSettings,
        IServiceScopeFactory scopeFactory,
        ILogger<SampleEventConsumer> logger)
        : base(
            consumerFactory,
            monitor,
            logger,
            kafkaSettings.Value.Topics.SampleEvent,
            kafkaSettings.Value.ConsumerTimeoutMs)
    {
        _scopeFactory = scopeFactory;

        _logger = logger;
    }

    protected override async Task ProcessEventAsync(SampleEvent @event, CancellationToken cancellationToken)
    {
        _logger.LogSampleEventReceived(@event.Id);

        await using var scope = _scopeFactory.CreateAsyncScope();

        var useCase = scope.ServiceProvider.GetRequiredService<IProcessSampleEventUseCase>();

        var processed = await useCase.ExecuteAsync(@event, cancellationToken);

        _logger.LogSampleEventHandled(@event.Id, processed);
    }
}
