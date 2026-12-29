using System.Text.Json.Serialization;
using Azure.Identity;
using Azure.Messaging.ServiceBus;
using Claims.Api.Infrastructure;
using Claims.Api.Infrastructure.Exceptions;
using Claims.Api.Infrastructure.Messaging;
using Claims.Api.Services;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;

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

// Add services to the container.

builder
    .Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter())
    );

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// I register ASP.NET Core health checks so the hosting
// infrastructure can monitor application availability.
//
// I register database connectivity as a readiness check
// rather than a liveness check.
//
// A database outage should affect traffic readiness
// without triggering unnecessary application restarts.

builder
    .Services.AddHealthChecks()
    .AddDbContextCheck<ClaimsDbContext>(name: "claims-db", tags: new[] { "ready" });

//One instance for the application lifetime, Shared thread-safe services

// AddSingleton:	One instance for the application lifetime	Shared thread-safe services
// AddScoped:	One instance per HTTP request	EF Core DbContext, application services(This would be the one once i add my database such as Postgre)
// AddTransient:	New instance each time resolved	Lightweight stateless services
builder.Services.AddScoped<IClaimService, ClaimService>();

builder.Services.AddDbContext<ClaimsDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("ClaimsDb"))
);

// My global error handler
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

// Register ServiceBusClient, please note this is Singleton given Thread-safe, reusable messaging clientient
builder.Services.AddSingleton<ServiceBusClient>(_ =>
{
    var fullyQualifiedNamespace = builder.Configuration["ServiceBus:FullyQualifiedNamespace"]
        ?? throw new InvalidOperationException("Service Bus namespace is not configured.");

    return new ServiceBusClient(fullyQualifiedNamespace, new DefaultAzureCredential());
});

// Register the publisher with dependency injection,
// It is thread-safe and designed for reuse. Creating clients repeatedly introduces unnecessary connection and resource overhead.
builder.Services.AddSingleton<IEventPublisher, ServiceBusEventPublisher>();

// I register the consumer as a hosted service so its
// lifecycle is managed by the ASP.NET Core host.
//
// This allows Claims.Api to process integration events
// independently of incoming HTTP requests.

builder.Services.AddHostedService<PolicyEligibilityValidatedConsumer>();

var app = builder.Build();

// Middleware ordering matters.
// Registering the exception handler early allows it to catch exceptions thrown by downstream middleware and endpoints.
app.UseExceptionHandler();

// Configure the HTTP request pipeline.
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
