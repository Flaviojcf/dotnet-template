using System.Diagnostics.CodeAnalysis;

namespace Company.SampleService.WebApi.Controllers.v1;

[ExcludeFromCodeCoverage]
internal static partial class CampaignsControllerLogs
{
    [LoggerMessage(1, LogLevel.Information, "Check eligibility request received for campaign {CampaignId} with trace {TraceId}.")]
    public static partial void LogCheckEligibilityReceived(this ILogger logger, Guid campaignId, string traceId);

    [LoggerMessage(2, LogLevel.Information, "Check eligibility request completed for campaign {CampaignId} with eligible {Eligible} and trace {TraceId}.")]
    public static partial void LogCheckEligibilityCompleted(this ILogger logger, Guid campaignId, bool eligible, string traceId);

    [LoggerMessage(3, LogLevel.Warning, "Check eligibility request failed for campaign {CampaignId} with error code {ErrorCode} and trace {TraceId}.")]
    public static partial void LogCheckEligibilityFailed(this ILogger logger, Guid campaignId, string errorCode, string traceId);
}
