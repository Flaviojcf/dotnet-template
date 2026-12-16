using System.Collections.Concurrent;
using Company.SampleService.Application.Common.Services;

namespace Company.SampleService.IntegratedTests.Configurations;

public sealed class RecordingNotificationService : ISampleNotificationService
{
    private readonly ConcurrentQueue<(string Recipient, string Message)> _sent = new();

    public IReadOnlyCollection<(string Recipient, string Message)> Sent => _sent;

    public Task SendAsync(string recipient, string message, CancellationToken cancellationToken)
    {
        _sent.Enqueue((recipient, message));

        return Task.CompletedTask;
    }
}
