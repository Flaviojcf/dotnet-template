#if (useAuth)
using Company.SampleService.Application.Features.Campaigns.CheckEligibility.Auth;
#endif
using Company.SampleService.Application.Features.Campaigns.CheckEligibility.Downstream;
using Company.SampleService.Application.Features.Campaigns.CheckEligibility.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Polly;
using Polly.Extensions.Http;
using Refit;

namespace Company.SampleService.Application.Features.Campaigns.CheckEligibility;

public static class DependencyInjection
{
    public static IServiceCollection AddCampaignEligibilityFeature(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<CampaignApiOptions>()
            .Bind(configuration.GetSection(CampaignApiOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(options => IsValidRetry(options.Retry), "CampaignApi:Retry must have Attempts between 0 and 10 and BaseDelayMilliseconds between 0 and 60000.")
            .ValidateOnStart();
#if (useAuth)

        services.AddTransient<ForwardUserBearerTokenHandler>();
#endif

        var refitClient = services.AddRefitClient<ICampaignEligibilityApi>()
            .ConfigureHttpClient(ConfigureHttpClient);
#if (useAuth)

        refitClient.AddHttpMessageHandler<ForwardUserBearerTokenHandler>();
#endif

        refitClient.AddPolicyHandler(CreateRetryPolicy);

        services.AddScoped<ICampaignEligibilityClient, CampaignEligibilityClient>();

        services.AddScoped<ICheckCampaignEligibilityUseCase, CheckCampaignEligibilityUseCase>();

        return services;
    }

    private static void ConfigureHttpClient(IServiceProvider serviceProvider, HttpClient client)
    {
        var options = serviceProvider.GetRequiredService<IOptions<CampaignApiOptions>>().Value;

        client.BaseAddress = new Uri(options.BaseUrl);

        client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
    }

    private static IAsyncPolicy<HttpResponseMessage> CreateRetryPolicy(IServiceProvider serviceProvider, HttpRequestMessage request)
    {
        var retry = serviceProvider.GetRequiredService<IOptions<CampaignApiOptions>>().Value.Retry;

        return HttpPolicyExtensions
            .HandleTransientHttpError()
            .WaitAndRetryAsync(
                retry.Attempts,
                attempt => TimeSpan.FromMilliseconds(retry.BaseDelayMilliseconds * attempt));
    }

    private static bool IsValidRetry(CampaignApiRetryOptions retry)
    {
        return retry.Attempts is >= 0 and <= 10 && retry.BaseDelayMilliseconds is >= 0 and <= 60000;
    }
}
