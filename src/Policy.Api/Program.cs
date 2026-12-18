using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Policy.Api.Infrastructure;
using Policy.Api.Services;
using Policy.Api.Infrastructure.Exceptions;
using Azure.Identity;
using Azure.Messaging.ServiceBus;



var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters
            .Add(new JsonStringEnumConverter());
    });

builder.Services.AddOpenApi();

builder.Services.AddDbContext<PolicyDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("PolicyDb")));

builder.Services.AddScoped<IPolicyService, PolicyService>();


builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddProblemDetails();

// Register ServiceBusClient, please note this is Singleton given Thread-safe, reusable messaging client
builder.Services.AddSingleton<ServiceBusClient>(_ =>
{
    var fullyQualifiedNamespace =
        builder.Configuration[
            "ServiceBus:FullyQualifiedNamespace"]
        ?? throw new InvalidOperationException(
            "Service Bus namespace is not configured.");

    return new ServiceBusClient(
        fullyQualifiedNamespace,
        new DefaultAzureCredential());
});

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
