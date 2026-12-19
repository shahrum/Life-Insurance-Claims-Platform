using Claims.Api.Infrastructure.Messaging;

namespace Claims.Api.Tests.Fakes;

public sealed class FakeEventPublisher : IEventPublisher
{
    public List<(string Topic, object Event)> PublishedEvents
        { get; } = new();

    public Task PublishAsync<T>(
        string topicName,
        T integrationEvent,
        CancellationToken cancellationToken = default
    ) where T : class
    {
        PublishedEvents.Add(
            (topicName, integrationEvent)
        );

        return Task.CompletedTask;
    }
}