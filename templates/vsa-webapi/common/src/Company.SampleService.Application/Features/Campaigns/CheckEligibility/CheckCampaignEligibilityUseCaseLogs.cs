using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;

namespace Company.SampleService.Application.Features.Campaigns.CheckEligibility;

[ExcludeFromCodeCoverage]
internal static partial class CheckCampaignEligibilityUseCaseLogs
{
    [LoggerMessage(1, LogLevel.Information, "Checking eligibility for campaign {CampaignId} and amount {Amount}.")]
    public static partial void LogCheckEligibilityStarted(this ILogger logger, Guid campaignId, decimal amount);

    [LoggerMessage(2, LogLevel.Information, "Eligibility check for campaign {CampaignId} completed with eligible {Eligible}.")]
    public static partial void LogCheckEligibilityCompleted(this ILogger logger, Guid campaignId, bool eligible);

    [LoggerMessage(3, LogLevel.Warning, "Eligibility check for campaign {CampaignId} rejected with error code {ErrorCode}: {Reason}")]
    public static partial void LogCheckEligibilityRejected(this ILogger logger, Guid campaignId, string errorCode, string reason);

    [LoggerMessage(4, LogLevel.Warning, "Eligibility check for campaign {CampaignId} failed with error code {ErrorCode}: {Reason}")]
    public static partial void LogCheckEligibilityFailed(this ILogger logger, Guid campaignId, string errorCode, string reason);
}
