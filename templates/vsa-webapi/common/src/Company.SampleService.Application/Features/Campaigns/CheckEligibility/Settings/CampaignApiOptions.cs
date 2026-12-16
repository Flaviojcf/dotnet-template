using System.ComponentModel.DataAnnotations;

namespace Company.SampleService.Application.Features.Campaigns.CheckEligibility.Settings;

public sealed class CampaignApiOptions
{
    public const string SectionName = "CampaignApi";

    [Required]
    [Url]
    public string BaseUrl { get; init; } = string.Empty;

    [Range(1, 300)]
    public int TimeoutSeconds { get; init; } = 10;

    public CampaignApiRetryOptions Retry { get; init; } = new();
}
