using System.Text.Json.Serialization;
using Azure.Identity;
using Azure.Messaging.ServiceBus;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Policy.Api.Infrastructure;
using Policy.Api.Infrastructure.Exceptions;
using Policy.Api.Infrastructure.Messaging;
using Policy.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// I use structured JSON console logging so container
// monitoring platforms can parse and query log properties.
//
// Writing logs to stdout allows the hosting infrastructure
// to collect them without application-managed log files.

builder.Logging.ClearProviders();

builder.Logging.AddJsonConsole(options =>
{
    options.IncludeScopes = true;
    options.UseUtcTimestamp = true;
    options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ";
});

builder
    .Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddOpenApi();

// I register ASP.NET Core health checks so the hosting
// infrastructure can monitor application availability.

// I register database connectivity as a readiness check
// rather than a liveness check.

builder
    .Services.AddHealthChecks()
    .AddDbContextCheck<PolicyDbContext>(name: "policy-db", tags: new[] { "ready" });

builder.Services.AddDbContext<PolicyDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("PolicyDb"))
);

builder.Services.AddScoped<IPolicyService, PolicyService>();

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddProblemDetails();

// Register ServiceBusClient, please note this is Singleton given Thread-safe, reusable messaging client
builder.Services.AddSingleton<ServiceBusClient>(_ =>
{
    var fullyQualifiedNamespace = builder.Configuration["ServiceBus:FullyQualifiedNamespace"]
        ?? throw new InvalidOperationException("Service Bus namespace is not configured.");

    return new ServiceBusClient(fullyQualifiedNamespace, new DefaultAzureCredential());
});

//Register the hosted service background sevice, Singleton hosted service managed by the application host
// AddHostedService additionally tells the application host to manage the worker's startup and shutdown.

// Can a BackgroundService directly inject a scoped DbContext?
// No. A hosted service is a singleton, whereas DbContext is scoped.
builder.Services.AddHostedService<ClaimSubmittedConsumer>();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

// I keep liveness independent of external dependencies.
// A temporary database or messaging outage should not
// cause unnecessary application restart loops.

app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });

// I use health check tags to select dependencies
// that determine whether the service is ready
// to receive incoming traffic.

app.MapHealthChecks(
    "/health/ready",
    new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") }
);

app.Run();
