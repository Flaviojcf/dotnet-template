using Company.SampleService.Domain;

namespace Company.SampleService.Application.UseCases.Items.CreateItem;

public interface ICreateItemUseCase
{
    Task<Result<CreateItemResponse>> ExecuteAsync(CreateItemRequest request, CancellationToken cancellationToken);
}
