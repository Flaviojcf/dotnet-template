using Company.SampleService.Application.UseCases.Items.GetItemById;
using Company.SampleService.CommonTestsUtilities.Builders.Items;
using Company.SampleService.CommonTestsUtilities.TestDoubles;
using Company.SampleService.Domain.Items;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;

namespace Company.SampleService.UnitTests.Application.UseCases.Items.GetItemById;

public sealed class GetItemByIdUseCaseTests
{
    private readonly InMemoryItemRepository _repository = new();
    private readonly GetItemByIdUseCase _sut;

    public GetItemByIdUseCaseTests()
    {
        _sut = new GetItemByIdUseCase(_repository, NullLogger<GetItemByIdUseCase>.Instance);
    }

    [Fact]
    public async Task Given_ExistingItem_When_Execute_Then_ShouldReturnItem()
    {
        // Arrange
        var item = new ItemBuilder().Build();

        await _repository.AddAsync(item, CancellationToken.None);

        // Act
        var result = await _sut.ExecuteAsync(new GetItemByIdRequest(item.Id), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        result.Value.Id.Should().Be(item.Id);

        result.Value.Name.Should().Be(item.Name);
    }

    [Fact]
    public async Task Given_UnknownItem_When_Execute_Then_ShouldReturnNotFoundError()
    {
        // Act
        var result = await _sut.ExecuteAsync(new GetItemByIdRequest(Guid.NewGuid()), CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();

        result.Error.Should().Be(ItemErrors.NotFound);
    }
}
