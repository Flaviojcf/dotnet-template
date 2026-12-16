using Microsoft.AspNetCore.Hosting;

namespace Company.SampleService.IntegratedTests.Configurations;

/// <summary>Same API, but with the real Refit client wired by AddRefitClient; only the HTTP is stubbed.</summary>
public sealed class RealExternalQuoteClientWebApplicationFactory : CustomWebApplicationFactory
{
    protected override bool UseRealExternalQuoteClient => true;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        // No retries: a failed call answers at once.
        builder.UseSetting("ExternalQuote:Retry:Attempts", "0");
    }
}
