namespace Company.SampleService.Infrastructure.Http.Settings;

public sealed class ExternalQuoteOptions
{
    public const string SectionName = "ExternalQuote";

    public string BaseUrl { get; init; } = string.Empty;

    public int TimeoutSeconds { get; init; } = 10;

    public ExternalQuoteRetryOptions Retry { get; init; } = new();
}
