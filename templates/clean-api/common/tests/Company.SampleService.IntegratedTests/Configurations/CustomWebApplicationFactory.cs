using System.Security.Cryptography;
using Company.SampleService.Application.Abstractions.ExternalServices;
using Company.SampleService.Application.Abstractions.Messaging;
using Company.SampleService.CommonTestsUtilities.TestDoubles;
using Company.SampleService.Domain.Abstractions;
using Company.SampleService.Domain.Items;
using Company.SampleService.WebApi;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http;

namespace Company.SampleService.IntegratedTests.Configurations;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    public InMemoryItemRepository Repository { get; } = new();

    public FakeUnitOfWork UnitOfWork { get; } = new();

    public FakeMessagePublisher Publisher { get; } = new();

    public FakeExternalQuoteClient ExternalQuoteClient { get; } = new();

    /// <summary>Answers the HTTP calls of the real Refit clients, when they are kept.</summary>
    public StubHttpMessageHandler ExternalHttp { get; } = new();

    /// <summary>Keeps the real IExternalQuoteClient (Refit + HttpClientFactory) and stubs only the HTTP.</summary>
    protected virtual bool UseRealExternalQuoteClient => false;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Test");

        // Settings validated on start (ValidateOnStart). Test-only values: never real secrets.
#if (useSqlServer)
        builder.UseSetting("ConnectionStrings:SqlServer", "Server=localhost;Database=integration_tests;Trusted_Connection=True;");

#endif
#if (usePostgreSql)
        builder.UseSetting("ConnectionStrings:PostgreSql", "Host=localhost;Database=integration_tests");

#endif
#if (useMongoDB)
        builder.UseSetting("MongoDb:ConnectionString", "mongodb://localhost:27017");

#endif
#if (useKafka)
        builder.UseSetting("KafkaSettings:BootstrapServers", "localhost:9092");

#endif
#if (useAuth)
        // Random key per test run: no literal key in the repository for the secret scan to flag.
        builder.UseSetting("JwtSettings:SecretKey", Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));

#endif
        builder.ConfigureServices(ReplaceExternalDependencies);
    }

    private void ReplaceExternalDependencies(IServiceCollection services)
    {
        services.RemoveAll<IItemRepository>();

        services.RemoveAll<IUnitOfWork>();

        services.RemoveAll<IMessagePublisher>();

        services.AddSingleton<IItemRepository>(Repository);

        services.AddSingleton<IUnitOfWork>(UnitOfWork);

        services.AddSingleton<IMessagePublisher>(Publisher);

        if (UseRealExternalQuoteClient)
        {
            // PostConfigureAll runs after the handler configured by AddRefitClient, so the stub wins.
            services.PostConfigureAll<HttpClientFactoryOptions>(options => options.HttpMessageHandlerBuilderActions.Add(UseExternalHttpStub));

            return;
        }

        services.RemoveAll<IExternalQuoteClient>();

        services.AddSingleton<IExternalQuoteClient>(ExternalQuoteClient);
    }

    private void UseExternalHttpStub(HttpMessageHandlerBuilder builder)
    {
        builder.PrimaryHandler = ExternalHttp;
    }
}
