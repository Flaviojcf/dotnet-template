using System.ComponentModel.DataAnnotations;

namespace Company.SampleService.WebApi.Settings;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required]
    [Url]
    public string Authority { get; init; } = string.Empty;

    [Required]
    public string Audience { get; init; } = string.Empty;

    public bool RequireHttpsMetadata { get; init; } = true;
}
