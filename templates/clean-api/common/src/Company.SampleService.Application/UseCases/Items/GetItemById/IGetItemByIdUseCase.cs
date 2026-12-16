using Company.SampleService.Domain;

namespace Company.SampleService.Application.UseCases.Items.GetItemById;

public interface IGetItemByIdUseCase
{
    Task<Result<GetItemByIdResponse>> ExecuteAsync(GetItemByIdRequest request, CancellationToken cancellationToken);
}
