using Company.SampleService.IntegratedTests.Configurations;
using FluentAssertions;

namespace Company.SampleService.IntegratedTests.Features;

public sealed class SampleEventConsumerTests : IClassFixture<CustomWebApplicationFactory>
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

    private readonly CustomWebApplicationFactory _factory;

    public SampleEventConsumerTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;

        _factory.CreateClient();
    }

    [Fact]
    public async Task Given_PublishedSampleEvent_When_TheWorkerConsumesIt_Then_SendsTheNotification()
    {
        // Arrange
        var recipient = $"{Guid.NewGuid():N}@example.com";

        // Act
        _factory.Kafka.Publish($$"""{"id":"{{Guid.NewGuid()}}","recipient":"{{recipient}}","message":"hello","occurredAt":"2026-01-01T00:00:00Z"}""");

        // Assert
        await WaitUntilAsync(() => _factory.Notifications.Sent.Any(sent => sent.Recipient == recipient));

        _factory.Notifications.Sent.Should().ContainSingle(sent => sent.Recipient == recipient).Which.Message.Should().Be("hello");
    }

    [Fact]
    public async Task Given_InvalidSampleEvent_When_TheWorkerConsumesIt_Then_SkipsItAndKeepsConsuming()
    {
        // Arrange
        var recipient = $"{Guid.NewGuid():N}@example.com";

        // Act
        _factory.Kafka.Publish("{\"id\":\"not-a-guid\"}");

        _factory.Kafka.Publish($$"""{"id":"{{Guid.NewGuid()}}","recipient":"{{recipient}}","message":"after invalid"}""");

        // Assert
        await WaitUntilAsync(() => _factory.Notifications.Sent.Any(sent => sent.Recipient == recipient));
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        using var timeout = new CancellationTokenSource(Timeout);

        while (!condition())
        {
            await Task.Delay(20, timeout.Token);
        }
    }
}
