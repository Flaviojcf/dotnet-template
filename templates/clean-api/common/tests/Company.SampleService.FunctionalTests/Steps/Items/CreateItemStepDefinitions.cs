using Company.SampleService.Application.UseCases.Items.CreateItem;
using Company.SampleService.CommonTestsUtilities.Builders.Items;
using Company.SampleService.CommonTestsUtilities.TestDoubles;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Reqnroll;

namespace Company.SampleService.FunctionalTests.Steps.Items;

[Binding]
public sealed class CreateItemStepDefinitions
{
    private CreateItemRequest _request = default!;
    private CreateItemResponse _response = default!;

    [Given("que eu possuo uma requisicao valida de item")]
    public void GivenQueEuPossuoUmaRequisicaoValidaDeItem()
    {
        _request = new CreateItemRequestBuilder().Build();
    }

    [When("eu executar o caso de uso de criacao")]
    public async Task WhenEuExecutarOCasoDeUsoDeCriacao()
    {
        var sut = new CreateItemUseCase(
#if (useFluentValidation)
            new CreateItemRequestValidator(),
#endif
            new InMemoryItemRepository(),
            new FakeUnitOfWork(),
            new FakeMessagePublisher(),
            NullLogger<CreateItemUseCase>.Instance);

        var result = await sut.ExecuteAsync(_request, CancellationToken.None);

        _response = result.Value;
    }

    [Then("o item deve ser criado com sucesso")]
    public void ThenOItemDeveSerCriadoComSucesso()
    {
        _response.Id.Should().NotBeEmpty();

        _response.Name.Should().Be(_request.Name);
    }
}
