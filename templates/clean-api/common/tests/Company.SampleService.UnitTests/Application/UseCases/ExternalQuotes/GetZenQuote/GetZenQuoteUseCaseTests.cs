using Company.SampleService.Application.UseCases.ExternalQuotes.GetZenQuote;
using Company.SampleService.CommonTestsUtilities.TestDoubles;
using Company.SampleService.Domain;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;

namespace Company.SampleService.UnitTests.Application.UseCases.ExternalQuotes.GetZenQuote;

public sealed class GetZenQuoteUseCaseTests
{
    private readonly FakeExternalQuoteClient _client = new();
    private readonly GetZenQuoteUseCase _sut;

    public GetZenQuoteUseCaseTests()
    {
        _sut = new GetZenQuoteUseCase(_client, NullLogger<GetZenQuoteUseCase>.Instance);
    }

    [Fact]
    public async Task Given_AvailableService_When_Execute_Then_ShouldReturnQuote()
    {
        // Arrange
        _client.Quote = "Design for failure.";

        // Act
        var result = await _sut.ExecuteAsync(CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        result.Value.Quote.Should().Be("Design for failure.");
    }

    [Fact]
    public async Task Given_UnavailableService_When_Execute_Then_ShouldReturnUnavailableError()
    {
        // Arrange
        _client.IsUnavailable = true;

        // Act
        var result = await _sut.ExecuteAsync(CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();

        result.Error.Type.Should().Be(ErrorType.Unavailable);
    }
}
