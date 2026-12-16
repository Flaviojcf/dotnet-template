using Company.SampleService.Application.Abstractions.Messaging;
using Company.SampleService.Domain;
using Company.SampleService.Domain.Abstractions;
using Company.SampleService.Domain.Items;
#if (useFluentValidation)
using FluentValidation;
#endif
using Microsoft.Extensions.Logging;

namespace Company.SampleService.Application.UseCases.Items.CreateItem;

public sealed class CreateItemUseCase : ICreateItemUseCase
{
#if (useFluentValidation)
    private const string InvalidRequestCode = "Item.InvalidRequest";

    private readonly IValidator<CreateItemRequest> _validator;
#endif
    private readonly IItemRepository _itemRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMessagePublisher _messagePublisher;
    private readonly ILogger<CreateItemUseCase> _logger;

    public CreateItemUseCase(
#if (useFluentValidation)
        IValidator<CreateItemRequest> validator,
#endif
        IItemRepository itemRepository,
        IUnitOfWork unitOfWork,
        IMessagePublisher messagePublisher,
        ILogger<CreateItemUseCase> logger)
    {
#if (useFluentValidation)
        _validator = validator;

#endif
        _itemRepository = itemRepository;

        _unitOfWork = unitOfWork;

        _messagePublisher = messagePublisher;

        _logger = logger;
    }

    public async Task<Result<CreateItemResponse>> ExecuteAsync(CreateItemRequest request, CancellationToken cancellationToken)
    {
#if (useFluentValidation)
        var validation = await _validator.ValidateAsync(request, cancellationToken);

        if (!validation.IsValid)
        {
            var reason = validation.Errors[0].ErrorMessage;

            _logger.LogCreateItemRejected(InvalidRequestCode, reason);

            return Error.Validation(InvalidRequestCode, reason);
        }

#endif
        if (await _itemRepository.ExistsByNameAsync(request.Name, cancellationToken))
        {
            _logger.LogCreateItemRejected(ItemErrors.AlreadyExists.Code, ItemErrors.AlreadyExists.Message);

            return ItemErrors.AlreadyExists;
        }

        var itemResult = Item.Create(request.Name, request.Price);

        if (itemResult.IsFailure)
        {
            _logger.LogCreateItemRejected(itemResult.Error.Code, itemResult.Error.Message);

            return itemResult.Error;
        }

        var item = itemResult.Value;

        await _itemRepository.AddAsync(item, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _messagePublisher.PublishAsync(
            new ItemCreatedMessage(item.Id, item.Name, item.Price, item.CreatedAt),
            cancellationToken);

        _logger.LogItemCreated(item.Id);

        return new CreateItemResponse(item.Id, item.Name, item.Price, item.CreatedAt);
    }
}
