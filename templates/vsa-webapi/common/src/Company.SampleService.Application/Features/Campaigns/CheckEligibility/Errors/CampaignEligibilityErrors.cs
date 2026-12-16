using System.Net;
using Company.SampleService.Application.Common.Results;

namespace Company.SampleService.Application.Features.Campaigns.CheckEligibility.Errors;

public static class CampaignEligibilityErrors
{
    public static Error DonorDocumentRequired()
    {
        return Error.Validation(
            "CampaignEligibility.DonorDocumentRequired",
            "Donor document is required.");
    }

    public static Error AmountMustBePositive()
    {
        return Error.Validation(
            "CampaignEligibility.AmountMustBePositive",
            "Amount must be greater than zero.");
    }

    public static Error DownstreamUnsuccessful(HttpStatusCode statusCode)
    {
        return Error.Failure(
            "CampaignEligibility.DownstreamUnsuccessful",
            $"Campaign API returned an unsuccessful response: {(int)statusCode}.");
    }

    public static Error Timeout()
    {
        return Error.Failure(
            "CampaignEligibility.Timeout",
            "Campaign API request timed out.");
    }

    public static Error Canceled()
    {
        return Error.Failure(
            "CampaignEligibility.Canceled",
            "Campaign eligibility request was canceled.");
    }

    public static Error RequestFailed()
    {
        return Error.Failure(
            "CampaignEligibility.RequestFailed",
            "Campaign API request failed.");
    }

    public static Error Unexpected()
    {
        return Error.Failure(
            "CampaignEligibility.Unexpected",
            "Unexpected error while calling Campaign API.");
    }
}
