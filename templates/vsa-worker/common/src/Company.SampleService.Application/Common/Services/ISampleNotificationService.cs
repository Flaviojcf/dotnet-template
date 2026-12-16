namespace Company.SampleService.Application.Common.Services;

public interface ISampleNotificationService
{
    Task SendAsync(string recipient, string message, CancellationToken cancellationToken);
}
