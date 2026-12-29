using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Order.Api.Endpoints;
using Order.Api.Health;
using Order.Api.Middleware;
using Order.Application.Abstractions;
using Order.Application.Services;
using Order.Infrastructure;
using Order.Infrastructure.Persistence;
using ShopFlow.BuildingBlocks.Health;

var builder = WebApplication.CreateBuilder(args);
var authority = builder.Configuration["Jwt:Authority"]
    ?? throw new InvalidOperationException("Jwt:Authority is required.");
var audience = builder.Configuration["Jwt:Audience"]
    ?? throw new InvalidOperationException("Jwt:Audience is required.");

builder.Services.AddOpenApi();
builder.Services.AddValidation();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<OrderExceptionHandler>();
builder.Services.AddOrderInfrastructure(builder.Configuration);
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.Authority = authority;
        options.Audience = audience;
        options.RequireHttpsMetadata = builder.Configuration.GetValue(
            "Jwt:RequireHttpsMetadata",
            true);
    });
builder.Services.AddAuthorization();
builder.Services.AddShopFlowHealthChecks();
builder.Services.AddHealthChecks()
    .AddCheck<OrderDatabaseHealthCheck>("order-database", tags: ["ready"]);

var app = builder.Build();

if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Database:ApplyMigrations"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<OrderDbContext>()
        .Database.MigrateAsync();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();
app.MapOrderEndpoints();
app.MapShopFlowHealthChecks();
app.Run();

public partial class Program { }
