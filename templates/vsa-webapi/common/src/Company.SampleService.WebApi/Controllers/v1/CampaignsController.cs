using System.Diagnostics;
using Company.SampleService.Application.Common.Results;
using Company.SampleService.Application.Features.Campaigns.CheckEligibility;
using Company.SampleService.Application.Features.Campaigns.CheckEligibility.Contracts;
using Company.SampleService.WebApi.Models;
#if (useAuth)
using Microsoft.AspNetCore.Authorization;
#endif
using Microsoft.AspNetCore.Mvc;

namespace Company.SampleService.WebApi.Controllers.v1;

[ApiController]
[Route("api/v1/campaigns")]
public sealed class CampaignsController : ControllerBase
{
    private readonly ILogger<CampaignsController> _logger;

    public CampaignsController(ILogger<CampaignsController> logger)
    {
        _logger = logger;
    }

    [HttpGet("{campaignId:guid}/eligibility")]
#if (useAuth)
    [Authorize]
#endif
    [ProducesResponseType<ApiResponse<CheckCampaignEligibilityResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<CheckCampaignEligibilityResponse>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResponse<CheckCampaignEligibilityResponse>>(StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<ApiResponse<CheckCampaignEligibilityResponse>>> CheckEligibility(
        [FromRoute] Guid campaignId,
        [FromQuery] CheckCampaignEligibilityQuery query,
        [FromServices] ICheckCampaignEligibilityUseCase useCase,
        CancellationToken cancellationToken)
    {
        var traceId = Activity.Current?.TraceId.ToString() ?? HttpContext.TraceIdentifier;

        _logger.LogCheckEligibilityReceived(campaignId, traceId);

        var result = await useCase.ExecuteAsync(
            new CheckCampaignEligibilityRequest(campaignId, query.DonorDocument, query.Amount),
            cancellationToken);

        if (result.IsFailure)
        {
            _logger.LogCheckEligibilityFailed(campaignId, result.Error.Code, traceId);

            return ToFailureResponse(result.Error);
        }

        _logger.LogCheckEligibilityCompleted(campaignId, result.Value.Eligible, traceId);

        return Ok(ApiResponse<CheckCampaignEligibilityResponse>.FromSuccess(result.Value));
    }

    private ActionResult<ApiResponse<CheckCampaignEligibilityResponse>> ToFailureResponse(Error error)
    {
        var response = ApiResponse<CheckCampaignEligibilityResponse>.FromFailure(error.Message);

        return error.Type switch
        {
            ErrorType.Validation => BadRequest(response),
            ErrorType.NotFound => NotFound(response),
            ErrorType.Conflict => Conflict(response),
            _ => StatusCode(StatusCodes.Status502BadGateway, response)
        };
    }
}
