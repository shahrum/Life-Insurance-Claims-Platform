using Azure.Messaging.ServiceBus;

namespace Policy.Api.Infrastructure.Messaging;

using MyClaims.Contracts.Events;

// A BackgroundService is an implementation of IHostedService designed for
// long-running asynchronous tasks that operate independently of incoming HTTP requests.
// Common use cases include message consumers, scheduled jobs, queue processing and background data synchronisation.
public class ClaimSubmittedConsumer : BackgroundService
{
    private readonly ServiceBusClient _serviceBusClient;
    private readonly ServiceBusProcessor _processor;
    private readonly ILogger<ClaimSubmittedConsumer> _logger;

    public ClaimSubmittedConsumer(
        ServiceBusClient serviceBusClient,
        ILogger<ClaimSubmittedConsumer> logger
    )
    {
        _serviceBusClient = serviceBusClient;
        _logger = logger;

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

    private Task ProcessMessageAsync(ProcessMessageEventArgs args)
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

        return Task.CompletedTask;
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
