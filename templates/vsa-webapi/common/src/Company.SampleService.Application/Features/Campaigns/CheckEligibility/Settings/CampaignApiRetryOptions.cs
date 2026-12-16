using System.ComponentModel.DataAnnotations;

namespace Company.SampleService.Application.Features.Campaigns.CheckEligibility.Settings;

public sealed class CampaignApiRetryOptions
{
    [Range(0, 10)]
    public int Attempts { get; init; } = 3;

    [Range(0, 60000)]
    public int BaseDelayMilliseconds { get; init; } = 200;
}
