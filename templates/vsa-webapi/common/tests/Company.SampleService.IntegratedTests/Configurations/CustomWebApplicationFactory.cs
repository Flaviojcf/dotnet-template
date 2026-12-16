using Company.SampleService.Application.Features.Campaigns.CheckEligibility.Downstream;
using Company.SampleService.WebApi;
#if (useAuth)
using Microsoft.AspNetCore.Authentication;
#endif
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Refit;

namespace Company.SampleService.IntegratedTests.Configurations;

/// <summary>
/// Runs the real Web API pipeline in memory. Only the edges are replaced: the downstream
/// Campaign API answers from <see cref="FakeCampaignApiHandler"/> and, with authentication,
/// bearer tokens are accepted by a test scheme.
/// </summary>
public sealed class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    public FakeCampaignApiHandler CampaignApi { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Test");

        builder.ConfigureTestServices(ReplaceEdges);
    }

    private void ReplaceEdges(IServiceCollection services)
    {
        services.AddHttpClient(UniqueName.ForType<ICampaignEligibilityApi>())
            .ConfigurePrimaryHttpMessageHandler(() => CampaignApi);
#if (useAuth)

        services.AddAuthentication(TestAuthHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, null);
#endif
    }
}
