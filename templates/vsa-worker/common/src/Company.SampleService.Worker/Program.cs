using Company.SampleService.Application.DependencyInjection;
using Company.SampleService.Worker.DependencyInjection;

namespace Company.SampleService.Worker;

public class Program
{
    protected Program() { }

    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Application settings mounted by the platform chart (config repository), overridden by
        // environment variables (Infisical secrets), so the environment always wins.
        builder.Configuration
            .AddJsonFile("config/appsettings.json", optional: true, reloadOnChange: false)
            .AddEnvironmentVariables();

        builder.Services.AddApplication(builder.Configuration);

        builder.Services.AddWorkerHost(builder.Configuration);

        var app = builder.Build();

        app.UseWorkerHost();

        app.Run();
    }
}
