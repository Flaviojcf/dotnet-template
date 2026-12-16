using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;

namespace Company.SampleService.Application.Features.Campaigns.CheckEligibility.Downstream;

[ExcludeFromCodeCoverage]
internal static partial class CampaignEligibilityClientLogs
{
    [LoggerMessage(1, LogLevel.Debug, "Calling Campaign API eligibility endpoint for campaign {CampaignId}.")]
    public static partial void LogCampaignApiCallStarted(this ILogger logger, Guid campaignId);

    [LoggerMessage(2, LogLevel.Information, "Campaign API answered for campaign {CampaignId} with eligible {Eligible}.")]
    public static partial void LogCampaignApiCallSucceeded(this ILogger logger, Guid campaignId, bool eligible);

    [LoggerMessage(3, LogLevel.Warning, "Campaign API returned status {StatusCode} for campaign {CampaignId}.")]
    public static partial void LogCampaignApiUnsuccessful(this ILogger logger, Exception exception, Guid campaignId, int statusCode);

    [LoggerMessage(4, LogLevel.Information, "Campaign API call for campaign {CampaignId} was canceled by the caller.")]
    public static partial void LogCampaignApiCanceled(this ILogger logger, Guid campaignId);

    [LoggerMessage(5, LogLevel.Warning, "Campaign API timed out for campaign {CampaignId}.")]
    public static partial void LogCampaignApiTimedOut(this ILogger logger, Exception exception, Guid campaignId);

    [LoggerMessage(6, LogLevel.Warning, "Campaign API request failed for campaign {CampaignId}.")]
    public static partial void LogCampaignApiRequestFailed(this ILogger logger, Exception exception, Guid campaignId);

    [LoggerMessage(7, LogLevel.Error, "Unexpected error while calling Campaign API for campaign {CampaignId}.")]
    public static partial void LogCampaignApiUnexpectedError(this ILogger logger, Exception exception, Guid campaignId);
}
