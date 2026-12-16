using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Policy.Api.Infrastructure;
using Policy.Api.Services;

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


var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
