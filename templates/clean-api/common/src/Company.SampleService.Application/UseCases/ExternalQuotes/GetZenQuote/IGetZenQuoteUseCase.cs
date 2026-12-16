using Company.SampleService.Domain;

namespace Company.SampleService.Application.UseCases.ExternalQuotes.GetZenQuote;

public interface IGetZenQuoteUseCase
{
    Task<Result<GetZenQuoteResponse>> ExecuteAsync(CancellationToken cancellationToken);
}
