using Azure.Messaging.ServiceBus;
using MyClaims.Contracts.Events;
using Policy.Api.Domain;
using Policy.Api.DTOs;
using Policy.Api.Services;

namespace Policy.Api.Infrastructure.Messaging;

// A BackgroundService is an implementation of IHostedService designed for
// long-running asynchronous tasks that operate independently of incoming HTTP requests.
// Common use cases include message consumers, scheduled jobs, queue processing and background data synchronisation.
public class ClaimSubmittedConsumer : BackgroundService
{
    private readonly ServiceBusClient _serviceBusClient;
    private readonly ServiceBusProcessor _processor;
    private readonly ILogger<ClaimSubmittedConsumer> _logger;
    private readonly IServiceScopeFactory _scopeFactory;

    public ClaimSubmittedConsumer(
        ServiceBusClient serviceBusClient,
        ILogger<ClaimSubmittedConsumer> logger,
        IServiceScopeFactory scopeFactory
    )
    {
        _serviceBusClient = serviceBusClient;
        _logger = logger;
        _scopeFactory = scopeFactory;

        // ServiceBusClient: Reusable, thread-safe client used to create senders, receivers and processors.
        // ServiceBusProcessor: Higher-level component that continuously receives messages, invokes message handlers and manages concurrent processing.
        _processor = _serviceBusClient.CreateProcessor(
            "claim-submitted",
            "policy-service",
            new ServiceBusProcessorOptions
            {
                AutoCompleteMessages = false,
                MaxConcurrentCalls = 1,
                ReceiveMode = ServiceBusReceiveMode.PeekLock,
            }
        );
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _processor.ProcessMessageAsync += ProcessMessageAsync; // Registers the message handler
        _processor.ProcessErrorAsync += ProcessErrorAsync; // Registers the error handler

        try
        {
            await _processor.StartProcessingAsync(stoppingToken);

            _logger.LogInformation("ClaimSubmittedConsumer started");

            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal application shutdown.
        }
        finally
        {
            await _processor.StopProcessingAsync();
            await _processor.DisposeAsync();

            _logger.LogInformation("ClaimSubmittedConsumer stopped");
        }
    }

    private async Task ProcessMessageAsync(ProcessMessageEventArgs args)
    {
        var claimSubmitted = args.Message.Body.ToObjectFromJson<ClaimSubmitted>()
            ?? throw new InvalidOperationException("ClaimSubmitted message body is empty.");

        // Structured logging preserves ClaimId as a searchable property, allowing us to query and correlate logs
        //  in systems such as Azure Application Insights. This becomes particularly valuable
        //  in distributed microservice architectures

        _logger.LogInformation(
            "Received ClaimSubmitted event. EventId: {EventId}, ClaimId: {ClaimId}, PolicyId: {PolicyId}",
            claimSubmitted.EventId,
            claimSubmitted.ClaimId,
            claimSubmitted.PolicyId
        );

        // using var: Disposes the scope when the method exits
        // Create scopre:  Creates a new scope for the current message

        // What is a captive dependency?
        // A captive dependency occurs when a longer-lived service holds a shorter-lived dependency beyond its intended lifetime.
        // For example, injecting a scoped DbContext into a singleton could cause:
        // - Incorrect database context lifetime.
        // - Stale tracked entities.
        // - Thread-safety issues.
        // - Unnecessary memory retention.
        // Creating a scope per message avoids this problem
        using var scope = _scopeFactory.CreateScope();

        var policyService = scope.ServiceProvider.GetRequiredService<IPolicyService>();

        if (
            !Enum.TryParse<CoverageType>(
                claimSubmitted.ClaimType,
                ignoreCase: true,
                out var coverage
            ) || !Enum.IsDefined(coverage)
        )
        {
            throw new InvalidOperationException(
                $"Unsupported claim type: {claimSubmitted.ClaimType}"
            );
        }

        var request = new ValidateEligibilityRequest(
            PolicyId: claimSubmitted.PolicyId,
            CustomerId: claimSubmitted.CustomerId,
            Coverage: coverage,
            // I've chosen the claim submission timestamp as the assessment date for this demonstration. In a real insurance platform,
            //  eligibility may instead depend on the insured event or injury date, according to business requirements.
            AssessmentDate: claimSubmitted.SubmittedAt
        );

        // I reuse PolicyService rather than query the database directly inside the consumer?
        // Because i want to separate messaging infrastructure from business logic.
        // Both our REST controller and background consumer can invoke the same application service, ensuring consistent eligibility rules regardless of how the request arrives.
        // This demonstrates separation of concerns, reusability, dependency inversion and transport-independent business logic.

        var eligibility = await policyService.ValidateEligibilityAsync(
            request,
            args.CancellationToken
        );

        _logger.LogInformation(
            "Policy eligibility evaluated. ClaimId: {ClaimId}, IsEligible: {IsEligible}, Reason: {Reason}",
            claimSubmitted.ClaimId,
            eligibility.IsEligible,
            eligibility.Reason
        );

        // Why publish an event instead of calling Claims.Api through REST?
        // Asynchronous messaging provides:
        // - Loose coupling between microservices.
        // - Independent service availability.
        // - Independent scaling.
        // - Durable message delivery.
        // - Eventual consistency.
        // Policy.Api can publish the eligibility result even when Claims.Api is temporarily unavailable.

        // No. REST is appropriate when an immediate response is required. Messaging is appropriate when workflows can operate asynchronously.

        // Technical debt
        // For now, I am creating the sender inside the message handler for simplicity.
        // Before finalising the project, I should consider reusing senders, extracting publishing into a dedicated abstraction and implementing idempotency.
        var eligibilityValidated = new PolicyEligibilityValidated(
            EventId: Guid.NewGuid(),
            CorrelationId: claimSubmitted.ClaimId,
            ClaimId: claimSubmitted.ClaimId,
            PolicyId: claimSubmitted.PolicyId,
            IsEligible: eligibility.IsEligible,
            Reason: eligibility.Reason,
            OccurredAt: DateTime.UtcNow
        );

        var message = new ServiceBusMessage(BinaryData.FromObjectAsJson(eligibilityValidated))
        {
            ContentType = "application/json",
            Subject = nameof(PolicyEligibilityValidated),
            MessageId = eligibilityValidated.EventId.ToString(),
            CorrelationId = eligibilityValidated.CorrelationId.ToString(),
        };

        await using var sender = _serviceBusClient.CreateSender("policy-eligibility-validated");

        await sender.SendMessageAsync(message, args.CancellationToken);

        _logger.LogInformation(
            "Published PolicyEligibilityValidated event. EventId: {EventId}, ClaimId: {ClaimId}, IsEligible: {IsEligible}",
            eligibilityValidated.EventId,
            eligibilityValidated.ClaimId,
            eligibilityValidated.IsEligible
        );

        // I acknowledge the incoming message only after successfully
        // publishing the eligibility result.
        //
        // If publishing succeeds but acknowledgement fails,
        // Service Bus may redeliver the original message.
        //
        // Claims.Api now provides domain-level idempotency for
        // sequential duplicate eligibility results, even when
        // those events have different EventIds.
        //
        // However, Policy.Api can still repeat the assessment
        // and publish additional events. Changes to policy data
        // between deliveries could also produce conflicting results.
        //
        // During my initial research, I identified stable event
        // identifiers, transactional inbox and outbox patterns,
        // and broker duplicate detection as potential improvements.
        //
        // I would investigate these approaches further based on
        // the actual failure scenarios, consistency requirements
        // and business requirements of a production system.
        //
        // TODO: Implement producer-side reliability and
        // durable duplicate processing protection.

        await args.CompleteMessageAsync(args.Message, args.CancellationToken);

        _logger.LogInformation(
            "ClaimSubmitted message completed. MessageId: {MessageId}",
            args.Message.MessageId
        );
    }

    private Task ProcessErrorAsync(ProcessErrorEventArgs args)
    {
        _logger.LogError(
            args.Exception,
            "Service Bus processing error. Source: {ErrorSource}, Entity: {EntityPath}",
            args.ErrorSource,
            args.EntityPath
        );

        return Task.CompletedTask;
    }
}
