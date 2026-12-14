using Claims.Api.Services;
using System.Text.Json.Serialization;
using Claims.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers().AddJsonOptions(options => 
    options.JsonSerializerOptions.Converters.Add(
        new JsonStringEnumConverter()
    )
);
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
//One instance for the application lifetime, Shared thread-safe services

// AddSingleton:	One instance for the application lifetime	Shared thread-safe services
// AddScoped:	One instance per HTTP request	EF Core DbContext, application services(This would be the one once i add my database such as Postgre)
// AddTransient:	New instance each time resolved	Lightweight stateless services
builder.Services.AddSingleton<IClaimService, ClaimService>();

builder.Services.AddDbContext<ClaimsDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("ClaimsDb")
    ));


var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
