using Company.SampleService.Application.Abstractions.ExternalServices;
using Company.SampleService.Domain;

namespace Company.SampleService.CommonTestsUtilities.TestDoubles;

/// <summary>Replaces the external quote service so tests never depend on the internet.</summary>
public sealed class FakeExternalQuoteClient : IExternalQuoteClient
{
    public static readonly Error UnavailableError = Error.Unavailable("ExternalQuote.Unavailable", "The external quote service is unavailable.");

    public string Quote { get; set; } = "Keep it logically awesome.";

    public bool IsUnavailable { get; set; }

    /// <summary>When set, the call throws it, to exercise the global exception handling.</summary>
    public Exception? Failure { get; set; }

    public Task<Result<string>> GetZenAsync(CancellationToken cancellationToken)
    {
        if (Failure is not null)
        {
            throw Failure;
        }

        if (IsUnavailable)
        {
            return Task.FromResult<Result<string>>(UnavailableError);
        }

        return Task.FromResult<Result<string>>(Quote);
    }
}
