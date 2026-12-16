using Company.SampleService.Application.Common.Services;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;

namespace Company.SampleService.UnitTests.Application.Common.Services;

public sealed class SampleNotificationServiceTests
{
    [Fact]
    public async Task Given_Message_When_SendAsync_Then_Completes()
    {
        // Arrange
        var sut = new SampleNotificationService(NullLogger<SampleNotificationService>.Instance);

        // Act
        var send = () => sut.SendAsync("user@example.com", "hello", CancellationToken.None);

        // Assert
        await send.Should().NotThrowAsync();
    }

    [Fact]
    public async Task Given_CanceledToken_When_SendAsync_Then_Throws()
    {
        // Arrange
        var sut = new SampleNotificationService(NullLogger<SampleNotificationService>.Instance);

        // Act
        var send = () => sut.SendAsync("user@example.com", "hello", new CancellationToken(canceled: true));

        // Assert
        await send.Should().ThrowAsync<OperationCanceledException>();
    }
}
