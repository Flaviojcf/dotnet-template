namespace Company.SampleService.Infrastructure.SqlServer.Settings;

public sealed class SqlServerConnectionStrings
{
    public const string SectionName = "ConnectionStrings";

    public string SqlServer { get; set; } = string.Empty;
}
