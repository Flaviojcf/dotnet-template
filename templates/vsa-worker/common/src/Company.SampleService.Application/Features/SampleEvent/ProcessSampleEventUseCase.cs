using Company.SampleService.Application.Common.Services;
using Microsoft.Extensions.Logging;

namespace Company.SampleService.Application.Features.SampleEvent;

public sealed class ProcessSampleEventUseCase : IProcessSampleEventUseCase
{
    private const string InvalidEventCode = "SampleEvent.Invalid";

    private readonly ISampleNotificationService _notificationService;
    private readonly ILogger<ProcessSampleEventUseCase> _logger;

    public ProcessSampleEventUseCase(
        ISampleNotificationService notificationService,
        ILogger<ProcessSampleEventUseCase> logger)
    {
        _notificationService = notificationService;

        _logger = logger;
    }

    public async Task<bool> ExecuteAsync(SampleEvent sampleEvent, CancellationToken cancellationToken)
    {
        _logger.LogProcessSampleEventStarted(sampleEvent.Id);

        if (string.IsNullOrWhiteSpace(sampleEvent.Recipient) || string.IsNullOrWhiteSpace(sampleEvent.Message))
        {
            _logger.LogProcessSampleEventRejected(sampleEvent.Id, InvalidEventCode, "Recipient and message are required.");

            return false;
        }

        await _notificationService.SendAsync(sampleEvent.Recipient, sampleEvent.Message, cancellationToken);

        _logger.LogProcessSampleEventCompleted(sampleEvent.Id);

        return true;
    }
}
