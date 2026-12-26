using Azure.Messaging.ServiceBus;
using Microsoft.EntityFrameworkCore;
using MyClaims.Contracts.Events;

namespace Claims.Api.Infrastructure.Messaging;

public class PolicyEligibilityValidatedConsumer : BackgroundService
{
    private readonly ServiceBusProcessor _processor;
    private readonly ILogger<PolicyEligibilityValidatedConsumer> _logger;
    private readonly IServiceScopeFactory _scopeFactory;

    public PolicyEligibilityValidatedConsumer(
        ServiceBusClient serviceBusClient,
        ILogger<PolicyEligibilityValidatedConsumer> logger,
        IServiceScopeFactory scopeFactory
    )
    {
        _logger = logger;
        _scopeFactory = scopeFactory;

        // I use a dedicated subscription so Claims.Api can
        // consume eligibility events independently of other services.
        //
        // PeekLock and manual settlement allow me to acknowledge
        // messages only after successful database persistence.

        _processor = serviceBusClient.CreateProcessor(
            "policy-eligibility-validated",
            "claims-service",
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
        _processor.ProcessMessageAsync += ProcessMessageAsync;
        _processor.ProcessErrorAsync += ProcessErrorAsync;

        try
        {
            await _processor.StartProcessingAsync(stoppingToken);

            _logger.LogInformation("PolicyEligibilityValidatedConsumer started");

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

            _logger.LogInformation("PolicyEligibilityValidatedConsumer stopped");
        }
    }

    private async Task ProcessMessageAsync(ProcessMessageEventArgs args)
    {
        var eligibilityValidated = args.Message.Body.ToObjectFromJson<PolicyEligibilityValidated>()
            ?? throw new InvalidOperationException(
                "PolicyEligibilityValidated message body is empty."
            );

        _logger.LogInformation(
            "Received PolicyEligibilityValidated event. EventId: {EventId}, ClaimId: {ClaimId}, IsEligible: {IsEligible}",
            eligibilityValidated.EventId,
            eligibilityValidated.ClaimId,
            eligibilityValidated.IsEligible
        );

        // I create a dependency injection scope per message
        // because the hosted service is a singleton while
        // DbContext has a scoped lifetime and is not thread-safe.

        using var scope = _scopeFactory.CreateScope();

        var dbContext = scope.ServiceProvider.GetRequiredService<ClaimsDbContext>();

        var claim = await dbContext.Claims.FirstOrDefaultAsync(
            c => c.Id == eligibilityValidated.ClaimId,
            args.CancellationToken
        );

        if (claim is null)
        {
            throw new InvalidOperationException(
                $"Claim {eligibilityValidated.ClaimId} was not found."
            );
        }

        // I verify that the eligibility result belongs to the
        // expected policy before modifying the claim.

        if (claim.PolicyId != eligibilityValidated.PolicyId)
        {
            throw new InvalidOperationException(
                "Eligibility result does not match the claim's policy."
            );
        }

        // I delegate state transitions to the domain entity
        // to preserve business invariants.
        //
        // For this demonstration, I access DbContext directly.
        // As the workflow grows, I should extract orchestration
        // into a dedicated application service.

        claim.ApplyPolicyEligibility(
            eligibilityValidated.IsEligible,
            eligibilityValidated.Reason,
            eligibilityValidated.OccurredAt
        );

        await dbContext.SaveChangesAsync(args.CancellationToken);

        _logger.LogInformation(
            "Claim eligibility persisted. ClaimId: {ClaimId}, Status: {Status}",
            claim.Id,
            claim.Status
        );

        // I acknowledge the message only after successfully
        // persisting the eligibility result in PostgreSQL.
        //
        // Acknowledging before persistence could cause permanent
        // message loss if the application crashes before saving.
        //
        // However, if persistence succeeds but acknowledgement
        // fails, Service Bus may redeliver the message.
        //
        // TODO: Introduce idempotent message processing to
        // prevent duplicate deliveries from causing unintended
        // business effects.

        await args.CompleteMessageAsync(args.Message, args.CancellationToken);

        _logger.LogInformation(
            "PolicyEligibilityValidated message completed. MessageId: {MessageId}",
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
