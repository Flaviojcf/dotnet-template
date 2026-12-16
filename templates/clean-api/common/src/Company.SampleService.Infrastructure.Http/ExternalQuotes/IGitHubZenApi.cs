using Refit;

namespace Company.SampleService.Infrastructure.Http.ExternalQuotes;

internal interface IGitHubZenApi
{
    [Get("/zen")]
    Task<string> GetZenAsync(CancellationToken cancellationToken);
}
