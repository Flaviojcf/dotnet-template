using Company.SampleService.Application.Common.Services;
using Company.SampleService.Application.Features.SampleEvent;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using SampleEventMessage = Company.SampleService.Application.Features.SampleEvent.SampleEvent;

namespace Company.SampleService.UnitTests.Application.Features.SampleEvent;

public sealed class ProcessSampleEventUseCaseTests
{
    private readonly ISampleNotificationService _notificationService = Substitute.For<ISampleNotificationService>();

    [Fact]
    public async Task Given_ValidEvent_When_ExecuteAsync_Then_SendsTheNotification()
    {
        // Arrange
        var sampleEvent = new SampleEventMessage(Guid.NewGuid(), "user@example.com", "hello", DateTimeOffset.UtcNow);

        var sut = CreateSut();

        // Act
        var processed = await sut.ExecuteAsync(sampleEvent, CancellationToken.None);

        // Assert
        processed.Should().BeTrue();

        await _notificationService.Received(1).SendAsync("user@example.com", "hello", Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("", "hello")]
    [InlineData("user@example.com", " ")]
    public async Task Given_EventWithoutRecipientOrMessage_When_ExecuteAsync_Then_RejectsWithoutSending(string recipient, string message)
    {
        // Arrange
        var sampleEvent = new SampleEventMessage(Guid.NewGuid(), recipient, message, DateTimeOffset.UtcNow);

        var sut = CreateSut();

        // Act
        var processed = await sut.ExecuteAsync(sampleEvent, CancellationToken.None);

        // Assert
        processed.Should().BeFalse();

        await _notificationService.DidNotReceiveWithAnyArgs().SendAsync(default!, default!, default);
    }

    private ProcessSampleEventUseCase CreateSut()
    {
        return new ProcessSampleEventUseCase(_notificationService, NullLogger<ProcessSampleEventUseCase>.Instance);
    }
}
