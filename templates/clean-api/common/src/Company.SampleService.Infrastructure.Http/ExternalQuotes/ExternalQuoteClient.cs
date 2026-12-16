using System.Diagnostics;
using Company.SampleService.Application.Abstractions.ExternalServices;
using Company.SampleService.Domain;
using Microsoft.Extensions.Logging;
using Refit;

namespace Company.SampleService.Infrastructure.Http.ExternalQuotes;

internal sealed class ExternalQuoteClient : IExternalQuoteClient
{
    private static readonly Error Unavailable = Error.Unavailable("ExternalQuote.Unavailable", "The external quote service is unavailable.");

    private readonly IGitHubZenApi _api;
    private readonly ILogger<ExternalQuoteClient> _logger;

    public ExternalQuoteClient(IGitHubZenApi api, ILogger<ExternalQuoteClient> logger)
    {
        _api = api;

        _logger = logger;
    }

    public async Task<Result<string>> GetZenAsync(CancellationToken cancellationToken)
    {
        var startedAt = Stopwatch.GetTimestamp();

        try
        {
            var quote = await _api.GetZenAsync(cancellationToken);

            _logger.LogZenQuoteReceived(Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds);

            return quote;
        }
        catch (ApiException exception)
        {
            _logger.LogZenQuoteFailed((int)exception.StatusCode, Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds, exception);

            return Unavailable;
        }
        catch (HttpRequestException exception)
        {
            _logger.LogZenQuoteUnreachable(Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds, exception);

            return Unavailable;
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogZenQuoteUnreachable(Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds, exception);

            return Unavailable;
        }
    }
}
