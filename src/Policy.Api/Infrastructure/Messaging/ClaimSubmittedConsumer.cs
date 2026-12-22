using Azure.Messaging.ServiceBus;

namespace Policy.Api.Infrastructure.Messaging;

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
    ILogger<ClaimSubmittedConsumer> logger)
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
                ReceiveMode = ServiceBusReceiveMode.PeekLock
            });
    }
    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "ClaimSubmittedConsumer started");
        // Keeps my temporary worker alive until cancellation
        await Task.Delay(
            Timeout.Infinite,
            stoppingToken);
    }
}