using Company.SampleService.Application.UseCases.ExternalQuotes.GetZenQuote;
using Company.SampleService.WebApi.Extensions;
using Company.SampleService.WebApi.Models;
using Microsoft.AspNetCore.Mvc;

namespace Company.SampleService.WebApi.Controllers.v1;

public sealed class ExternalQuotesController : BaseApiController
{
    private readonly ILogger<ExternalQuotesController> _logger;

    public ExternalQuotesController(ILogger<ExternalQuotesController> logger)
    {
        _logger = logger;
    }

    [HttpGet("zen")]
    [ProducesResponseType(typeof(ApiResponse<GetZenQuoteResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> GetZen(
        [FromServices] IGetZenQuoteUseCase getZenQuote,
        CancellationToken cancellationToken)
    {
        _logger.LogGetZenQuoteReceived(CurrentTraceId());

        var result = await getZenQuote.ExecuteAsync(cancellationToken);

        if (result.IsFailure)
        {
            _logger.LogGetZenQuoteFailed(result.Error.Code, result.Error.Type);

            return result.Error.ToActionResult();
        }

        _logger.LogGetZenQuoteCompleted();

        return Ok(ApiResponse<GetZenQuoteResponse>.FromSuccess(result.Value));
    }
}
