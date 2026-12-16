using Company.SampleService.Application.Common.Results;
using Company.SampleService.Application.Features.Campaigns.CheckEligibility.Contracts;
using Company.SampleService.Application.Features.Campaigns.CheckEligibility.Downstream;
using Company.SampleService.Application.Features.Campaigns.CheckEligibility.Errors;
using Microsoft.Extensions.Logging;

namespace Company.SampleService.Application.Features.Campaigns.CheckEligibility;

public sealed class CheckCampaignEligibilityUseCase : ICheckCampaignEligibilityUseCase
{
    private readonly ICampaignEligibilityClient _client;
    private readonly ILogger<CheckCampaignEligibilityUseCase> _logger;

    public CheckCampaignEligibilityUseCase(
        ICampaignEligibilityClient client,
        ILogger<CheckCampaignEligibilityUseCase> logger)
    {
        _client = client;

        _logger = logger;
    }

    public async Task<Result<CheckCampaignEligibilityResponse>> ExecuteAsync(
        CheckCampaignEligibilityRequest request,
        CancellationToken cancellationToken)
    {
        _logger.LogCheckEligibilityStarted(request.CampaignId, request.Amount);

        var validationError = Validate(request);

        if (validationError is not null)
        {
            _logger.LogCheckEligibilityRejected(request.CampaignId, validationError.Code, validationError.Message);

            return validationError;
        }

        var result = await _client.CheckAsync(request, cancellationToken);

        if (result.IsFailure)
        {
            _logger.LogCheckEligibilityFailed(request.CampaignId, result.Error.Code, result.Error.Message);

            return result;
        }

        _logger.LogCheckEligibilityCompleted(request.CampaignId, result.Value.Eligible);

        return result;
    }

    private static Error? Validate(CheckCampaignEligibilityRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.DonorDocument))
        {
            return CampaignEligibilityErrors.DonorDocumentRequired();
        }

        if (request.Amount <= 0)
        {
            return CampaignEligibilityErrors.AmountMustBePositive();
        }

        return null;
    }
}
