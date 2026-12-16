namespace Company.SampleService.Application.Features.SampleEvent;

public interface IProcessSampleEventUseCase
{
    /// <summary>Returns <c>false</c> when the event is rejected (invalid content) and nothing was sent.</summary>
    Task<bool> ExecuteAsync(SampleEvent sampleEvent, CancellationToken cancellationToken);
}
