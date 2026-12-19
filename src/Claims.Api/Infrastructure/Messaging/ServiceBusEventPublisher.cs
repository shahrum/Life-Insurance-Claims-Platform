
using Azure.Messaging.ServiceBus;

namespace Claims.Api.Infrastructure.Messaging;

public sealed class ServiceBusEventPublisher(
    ServiceBusClient client,
    ILogger<ServiceBusEventPublisher> logger
) : IEventPublisher
{
    public async Task PublishAsync<T>(
        string topicName,
        T integrationEvent,
        CancellationToken cancellationToken = default
    ) where T : class
    {
        await using var sender = client.CreateSender(topicName);

        var message = new ServiceBusMessage(
            BinaryData.FromObjectAsJson(integrationEvent))
        {
            ContentType = "application/json",
            Subject = typeof(T).Name
        };

        await sender.SendMessageAsync(
            message,
            cancellationToken
        );

        logger.LogInformation(
            "Published event {EventType} to topic {TopicName}",
            typeof(T).Name,
            topicName
        );
    }
}
