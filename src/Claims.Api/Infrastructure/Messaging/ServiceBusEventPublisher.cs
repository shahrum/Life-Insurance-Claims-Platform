
using Azure.Messaging.ServiceBus;
using MyClaims.Contracts.Events;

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

        if (integrationEvent is ClaimSubmitted claimSubmitted)
        {
            message.MessageId =
                claimSubmitted.EventId.ToString();

            message.CorrelationId =
                claimSubmitted.ClaimId.ToString();
        }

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
