using Company.SampleService.Application.UseCases.Items.CreateItem;
using Company.SampleService.Application.UseCases.Items.GetItemById;
using Company.SampleService.WebApi.Extensions;
using Company.SampleService.WebApi.Models;
using Microsoft.AspNetCore.Mvc;

namespace Company.SampleService.WebApi.Controllers.v1;

public sealed class ItemsController : BaseApiController
{
    private readonly ILogger<ItemsController> _logger;

    public ItemsController(ILogger<ItemsController> logger)
    {
        _logger = logger;
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<CreateItemResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(
        [FromBody] CreateItemRequest request,
        [FromServices] ICreateItemUseCase createItem,
        CancellationToken cancellationToken)
    {
        _logger.LogCreateItemReceived(request.Name, CurrentTraceId());

        var result = await createItem.ExecuteAsync(request, cancellationToken);

        if (result.IsFailure)
        {
            _logger.LogCreateItemFailed(result.Error.Code, result.Error.Type);

            return result.Error.ToActionResult();
        }

        _logger.LogCreateItemCompleted(result.Value.Id);

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.Value.Id, version = "1" },
            ApiResponse<CreateItemResponse>.FromSuccess(result.Value));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<GetItemByIdResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        [FromRoute] Guid id,
        [FromServices] IGetItemByIdUseCase getItemById,
        CancellationToken cancellationToken)
    {
        _logger.LogGetItemByIdReceived(id, CurrentTraceId());

        var result = await getItemById.ExecuteAsync(new GetItemByIdRequest(id), cancellationToken);

        if (result.IsFailure)
        {
            _logger.LogGetItemByIdFailed(id, result.Error.Code, result.Error.Type);

            return result.Error.ToActionResult();
        }

        _logger.LogGetItemByIdCompleted(id);

        return Ok(ApiResponse<GetItemByIdResponse>.FromSuccess(result.Value));
    }
}
