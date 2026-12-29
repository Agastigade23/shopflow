using Microsoft.EntityFrameworkCore;
using Payment.Api.Health;
using Payment.Application.Abstractions;
using Payment.Application.Services;
using Payment.Infrastructure;
using Payment.Infrastructure.Persistence;
using ShopFlow.BuildingBlocks.Health;

// Payment has no public HTTP API: it is driven entirely by OrderCreated events.
// The web host exists for MassTransit hosting, health checks, and container orchestration.
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IPaymentProcessor, PaymentProcessor>();
builder.Services.AddPaymentInfrastructure(builder.Configuration);
builder.Services.AddShopFlowHealthChecks();
builder.Services.AddHealthChecks()
    .AddCheck<PaymentDatabaseHealthCheck>("payment-database", tags: ["ready"]);

var app = builder.Build();

if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Database:ApplyMigrations"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<PaymentDbContext>()
        .Database.MigrateAsync();
}

app.MapShopFlowHealthChecks();
app.Run();

public partial class Program { }
