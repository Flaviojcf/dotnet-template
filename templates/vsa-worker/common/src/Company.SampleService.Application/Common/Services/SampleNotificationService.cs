using Microsoft.Extensions.Logging;

namespace Company.SampleService.Application.Common.Services;

/// <summary>Sample outbound integration: replace with the real notification provider.</summary>
public sealed class SampleNotificationService : ISampleNotificationService
{
    private readonly ILogger<SampleNotificationService> _logger;

    public SampleNotificationService(ILogger<SampleNotificationService> logger)
    {
        _logger = logger;
    }

    public Task SendAsync(string recipient, string message, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _logger.LogSampleNotificationSent(message.Length);

        return Task.CompletedTask;
    }
}
