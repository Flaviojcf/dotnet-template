using Company.SampleService.Domain;
using Company.SampleService.Domain.Items;
using Microsoft.Extensions.Logging;

namespace Company.SampleService.Application.UseCases.Items.GetItemById;

public sealed class GetItemByIdUseCase : IGetItemByIdUseCase
{
    private readonly IItemRepository _itemRepository;
    private readonly ILogger<GetItemByIdUseCase> _logger;

    public GetItemByIdUseCase(IItemRepository itemRepository, ILogger<GetItemByIdUseCase> logger)
    {
        _itemRepository = itemRepository;

        _logger = logger;
    }

    public async Task<Result<GetItemByIdResponse>> ExecuteAsync(GetItemByIdRequest request, CancellationToken cancellationToken)
    {
        var item = await _itemRepository.GetByIdAsync(request.Id, cancellationToken);

        if (item is null)
        {
            _logger.LogGetItemByIdRejected(request.Id, ItemErrors.NotFound.Code, ItemErrors.NotFound.Message);

            return ItemErrors.NotFound;
        }

        _logger.LogItemFound(item.Id);

        return new GetItemByIdResponse(item.Id, item.Name, item.Price, item.CreatedAt);
    }
}
