using Company.SampleService.Application.Common.Results;
using Company.SampleService.Application.Features.Campaigns.CheckEligibility;
using Company.SampleService.Application.Features.Campaigns.CheckEligibility.Contracts;
using Company.SampleService.Application.Features.Campaigns.CheckEligibility.Downstream;
using Company.SampleService.Application.Features.Campaigns.CheckEligibility.Errors;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace Company.SampleService.UnitTests.Application.Features.Campaigns.CheckEligibility;

public sealed class CheckCampaignEligibilityUseCaseTests
{
    private readonly ICampaignEligibilityClient _client = Substitute.For<ICampaignEligibilityClient>();

    [Fact]
    public async Task Given_ValidRequest_When_ExecuteAsync_Then_ReturnsTheDownstreamAnswer()
    {
        // Arrange
        var request = new CheckCampaignEligibilityRequest(Guid.NewGuid(), "12345678900", 50m);

        var expected = new CheckCampaignEligibilityResponse(request.CampaignId, request.DonorDocument, request.Amount, true, null);

        _client.CheckAsync(request, Arg.Any<CancellationToken>()).Returns(Result<CheckCampaignEligibilityResponse>.Success(expected));

        var sut = CreateSut();

        // Act
        var result = await sut.ExecuteAsync(request, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        result.Value.Should().Be(expected);
    }

    [Theory]
    [InlineData("", 10, "CampaignEligibility.DonorDocumentRequired")]
    [InlineData("12345678900", 0, "CampaignEligibility.AmountMustBePositive")]
    [InlineData("12345678900", -1, "CampaignEligibility.AmountMustBePositive")]
    public async Task Given_InvalidRequest_When_ExecuteAsync_Then_ReturnsValidationErrorWithoutCallingTheApi(string donorDocument, decimal amount, string errorCode)
    {
        // Arrange
        var request = new CheckCampaignEligibilityRequest(Guid.NewGuid(), donorDocument, amount);

        var sut = CreateSut();

        // Act
        var result = await sut.ExecuteAsync(request, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();

        result.Error.Type.Should().Be(ErrorType.Validation);

        result.Error.Code.Should().Be(errorCode);

        await _client.DidNotReceiveWithAnyArgs().CheckAsync(default!, default);
    }

    [Fact]
    public async Task Given_DownstreamFailure_When_ExecuteAsync_Then_PropagatesTheError()
    {
        // Arrange
        var request = new CheckCampaignEligibilityRequest(Guid.NewGuid(), "12345678900", 50m);

        _client.CheckAsync(request, Arg.Any<CancellationToken>()).Returns(Result<CheckCampaignEligibilityResponse>.Failure(CampaignEligibilityErrors.Timeout()));

        var sut = CreateSut();

        // Act
        var result = await sut.ExecuteAsync(request, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();

        result.Error.Code.Should().Be("CampaignEligibility.Timeout");
    }

    private CheckCampaignEligibilityUseCase CreateSut()
    {
        return new CheckCampaignEligibilityUseCase(_client, NullLogger<CheckCampaignEligibilityUseCase>.Instance);
    }
}
