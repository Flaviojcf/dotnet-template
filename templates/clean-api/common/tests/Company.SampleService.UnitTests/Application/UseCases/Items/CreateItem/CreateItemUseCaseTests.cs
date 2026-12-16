using Company.SampleService.Application.UseCases.Items.CreateItem;
using Company.SampleService.CommonTestsUtilities.Builders.Items;
using Company.SampleService.CommonTestsUtilities.TestDoubles;
using Company.SampleService.Domain;
using Company.SampleService.Domain.Items;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;

namespace Company.SampleService.UnitTests.Application.UseCases.Items.CreateItem;

public sealed class CreateItemUseCaseTests
{
    private readonly InMemoryItemRepository _repository = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeMessagePublisher _publisher = new();
    private readonly CreateItemUseCase _sut;

    public CreateItemUseCaseTests()
    {
        _sut = new CreateItemUseCase(
#if (useFluentValidation)
            new CreateItemRequestValidator(),
#endif
            _repository,
            _unitOfWork,
            _publisher,
            NullLogger<CreateItemUseCase>.Instance);
    }

    [Fact]
    public async Task Given_ValidRequest_When_Execute_Then_ShouldCreateItemAndPublishMessage()
    {
        // Arrange
        var request = new CreateItemRequestBuilder().Build();

        // Act
        var result = await _sut.ExecuteAsync(request, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        result.Value.Id.Should().NotBeEmpty();

        result.Value.Name.Should().Be(request.Name);

        _publisher.PublishedMessages.Should().ContainSingle().Which.Should().BeOfType<ItemCreatedMessage>();

        _unitOfWork.SaveChangesCalls.Should().Be(1);
    }

    [Fact]
    public async Task Given_DuplicatedName_When_Execute_Then_ShouldReturnConflictError()
    {
        // Arrange
        var request = new CreateItemRequestBuilder().Build();

        await _repository.AddAsync(new ItemBuilder().Build(name: request.Name), CancellationToken.None);

        // Act
        var result = await _sut.ExecuteAsync(request, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();

        result.Error.Should().Be(ItemErrors.AlreadyExists);

        _publisher.PublishedMessages.Should().BeEmpty();
    }

#if (useFluentValidation)
    [Fact]
    public async Task Given_TooShortName_When_Execute_Then_ShouldReturnValidationErrorBeforeTouchingTheRepository()
    {
        // Arrange
        var request = new CreateItemRequest("ab", 10);

        // Act
        var result = await _sut.ExecuteAsync(request, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();

        result.Error.Code.Should().Be("Item.InvalidRequest");

        _unitOfWork.SaveChangesCalls.Should().Be(0);
    }

#endif
    [Fact]
    public async Task Given_InvalidPrice_When_Execute_Then_ShouldReturnValidationError()
    {
        // Arrange
        var request = new CreateItemRequest("Notebook", 0);

        // Act
        var result = await _sut.ExecuteAsync(request, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();

        result.Error.Type.Should().Be(ErrorType.Validation);

        _unitOfWork.SaveChangesCalls.Should().Be(0);
    }
}
