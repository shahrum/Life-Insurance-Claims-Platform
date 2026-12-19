namespace Claims.Api.Infrastructure.Messaging;

// IEventPublisher is to decouple business logic from messaging infrastructure,
//  improve testability and allow infrastructure implementations to change independently.
public interface IEventPublisher
{
    Task PublishAsync<T>(
        string topicName,
        T integrationEvent,
        CancellationToken cancellationToken = default
    ) where T : class;
}