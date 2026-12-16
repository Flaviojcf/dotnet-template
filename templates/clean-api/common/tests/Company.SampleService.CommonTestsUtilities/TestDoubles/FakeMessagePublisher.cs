using Company.SampleService.Application.Abstractions.Messaging;

namespace Company.SampleService.CommonTestsUtilities.TestDoubles;

public sealed class FakeMessagePublisher : IMessagePublisher
{
    public List<object> PublishedMessages { get; } = [];

    public Task PublishAsync<TMessage>(TMessage message, CancellationToken cancellationToken = default)
    {
        PublishedMessages.Add(message!);

        return Task.CompletedTask;
    }
}
