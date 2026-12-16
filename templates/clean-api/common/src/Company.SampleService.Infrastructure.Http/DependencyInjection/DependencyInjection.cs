using Company.SampleService.Application.Abstractions.ExternalServices;
using Company.SampleService.Infrastructure.Http.ExternalQuotes;
using Company.SampleService.Infrastructure.Http.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Polly;
using Polly.Extensions.Http;
using Refit;

namespace Company.SampleService.Infrastructure.Http.DependencyInjection;

public static class DependencyInjection
{
    public static IServiceCollection AddHttpInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<ExternalQuoteOptions>()
            .Bind(configuration.GetSection(ExternalQuoteOptions.SectionName))
            .Validate(options => Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out _), "ExternalQuote:BaseUrl must be an absolute URL.")
            .Validate(options => options.TimeoutSeconds > 0, "ExternalQuote:TimeoutSeconds must be greater than zero.")
            .ValidateOnStart();

        services.AddRefitClient<IGitHubZenApi>()
            .ConfigureHttpClient(ConfigureExternalQuoteClient)
            .AddPolicyHandler((serviceProvider, _) => CreateExternalQuoteRetryPolicy(serviceProvider));

        services.AddScoped<IExternalQuoteClient, ExternalQuoteClient>();

        return services;
    }

    private static void ConfigureExternalQuoteClient(IServiceProvider serviceProvider, HttpClient client)
    {
        var externalQuote = serviceProvider.GetRequiredService<IOptions<ExternalQuoteOptions>>().Value;

        client.BaseAddress = new Uri(externalQuote.BaseUrl);

        client.Timeout = TimeSpan.FromSeconds(externalQuote.TimeoutSeconds);

        client.DefaultRequestHeaders.UserAgent.ParseAdd("Company.SampleService/1.0");
    }

    private static IAsyncPolicy<HttpResponseMessage> CreateExternalQuoteRetryPolicy(IServiceProvider serviceProvider)
    {
        var retry = serviceProvider.GetRequiredService<IOptions<ExternalQuoteOptions>>().Value.Retry;

        return HttpPolicyExtensions
            .HandleTransientHttpError()
            .WaitAndRetryAsync(
                retry.Attempts,
                attempt => TimeSpan.FromMilliseconds(retry.BaseDelayMilliseconds * attempt));
    }
}
