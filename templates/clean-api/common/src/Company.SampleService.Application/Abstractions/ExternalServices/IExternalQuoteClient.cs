using Company.SampleService.Domain;

namespace Company.SampleService.Application.Abstractions.ExternalServices;

public interface IExternalQuoteClient
{
    Task<Result<string>> GetZenAsync(CancellationToken cancellationToken);
}
