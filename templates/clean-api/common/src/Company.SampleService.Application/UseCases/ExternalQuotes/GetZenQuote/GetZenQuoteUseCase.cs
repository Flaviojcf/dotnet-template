using Company.SampleService.Application.Abstractions.ExternalServices;
using Company.SampleService.Domain;
using Microsoft.Extensions.Logging;

namespace Company.SampleService.Application.UseCases.ExternalQuotes.GetZenQuote;

public sealed class GetZenQuoteUseCase : IGetZenQuoteUseCase
{
    private readonly IExternalQuoteClient _externalQuoteClient;
    private readonly ILogger<GetZenQuoteUseCase> _logger;

    public GetZenQuoteUseCase(IExternalQuoteClient externalQuoteClient, ILogger<GetZenQuoteUseCase> logger)
    {
        _externalQuoteClient = externalQuoteClient;

        _logger = logger;
    }

    public async Task<Result<GetZenQuoteResponse>> ExecuteAsync(CancellationToken cancellationToken)
    {
        var quoteResult = await _externalQuoteClient.GetZenAsync(cancellationToken);

        if (quoteResult.IsFailure)
        {
            _logger.LogGetZenQuoteRejected(quoteResult.Error.Code, quoteResult.Error.Message);

            return quoteResult.Error;
        }

        _logger.LogZenQuoteRetrieved(quoteResult.Value.Length);

        return new GetZenQuoteResponse(quoteResult.Value);
    }
}
