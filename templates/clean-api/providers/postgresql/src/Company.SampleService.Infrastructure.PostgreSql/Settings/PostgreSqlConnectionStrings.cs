namespace Company.SampleService.Infrastructure.PostgreSql.Settings;

public sealed class PostgreSqlConnectionStrings
{
    public const string SectionName = "ConnectionStrings";

    public string PostgreSql { get; set; } = string.Empty;
}
