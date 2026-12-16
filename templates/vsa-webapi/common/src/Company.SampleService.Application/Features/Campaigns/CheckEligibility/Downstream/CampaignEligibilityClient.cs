using Company.SampleService.Application.Common.Results;
using Company.SampleService.Application.Features.Campaigns.CheckEligibility.Contracts;
using Company.SampleService.Application.Features.Campaigns.CheckEligibility.Errors;
using Microsoft.Extensions.Logging;
using Polly.Timeout;
using Refit;

namespace Company.SampleService.Application.Features.Campaigns.CheckEligibility.Downstream;

public sealed class CampaignEligibilityClient : ICampaignEligibilityClient
{
    private readonly ICampaignEligibilityApi _api;
    private readonly ILogger<CampaignEligibilityClient> _logger;

    public CampaignEligibilityClient(
        ICampaignEligibilityApi api,
        ILogger<CampaignEligibilityClient> logger)
    {
        _api = api;

        _logger = logger;
    }

    public async Task<Result<CheckCampaignEligibilityResponse>> CheckAsync(
        CheckCampaignEligibilityRequest request,
        CancellationToken cancellationToken)
    {
        _logger.LogCampaignApiCallStarted(request.CampaignId);

        try
        {
            var response = await _api.CheckEligibilityAsync(
                request.CampaignId,
                request.DonorDocument,
                request.Amount,
                cancellationToken);

            _logger.LogCampaignApiCallSucceeded(request.CampaignId, response.Eligible);

            return new CheckCampaignEligibilityResponse(
                response.CampaignId,
                response.DonorDocument,
                response.Amount,
                response.Eligible,
                response.Reason);
        }
        catch (ApiException exception)
        {
            _logger.LogCampaignApiUnsuccessful(exception, request.CampaignId, (int)exception.StatusCode);

            return CampaignEligibilityErrors.DownstreamUnsuccessful(exception.StatusCode);
        }
        catch (ApiRequestException exception)
        {
            if (cancellationToken.IsCancellationRequested && exception.InnerException is OperationCanceledException)
            {
                _logger.LogCampaignApiCanceled(request.CampaignId);

                return CampaignEligibilityErrors.Canceled();
            }

            if (exception.InnerException is OperationCanceledException or TimeoutRejectedException)
            {
                _logger.LogCampaignApiTimedOut(exception, request.CampaignId);

                return CampaignEligibilityErrors.Timeout();
            }

            _logger.LogCampaignApiRequestFailed(exception, request.CampaignId);

            return CampaignEligibilityErrors.RequestFailed();
        }
        catch (TimeoutRejectedException exception)
        {
            _logger.LogCampaignApiTimedOut(exception, request.CampaignId);

            return CampaignEligibilityErrors.Timeout();
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogCampaignApiTimedOut(exception, request.CampaignId);

            return CampaignEligibilityErrors.Timeout();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            _logger.LogCampaignApiCanceled(request.CampaignId);

            return CampaignEligibilityErrors.Canceled();
        }
        catch (HttpRequestException exception)
        {
            _logger.LogCampaignApiRequestFailed(exception, request.CampaignId);

            return CampaignEligibilityErrors.RequestFailed();
        }
        catch (Exception exception)
        {
            _logger.LogCampaignApiUnexpectedError(exception, request.CampaignId);

            return CampaignEligibilityErrors.Unexpected();
        }
    }
}
