using Catalog.Api.Endpoints;
using Catalog.Api.Health;
using Catalog.Application.Abstractions;
using Catalog.Application.Services;
using Catalog.Infrastructure;
using Catalog.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using ShopFlow.BuildingBlocks.Health;

var builder = WebApplication.CreateBuilder(args);
var authority = builder.Configuration["Jwt:Authority"]
    ?? throw new InvalidOperationException("Jwt:Authority is required.");
var audience = builder.Configuration["Jwt:Audience"]
    ?? throw new InvalidOperationException("Jwt:Audience is required.");

builder.Services.AddOpenApi();
builder.Services.AddValidation();
builder.Services.AddProblemDetails();
builder.Services.AddCatalogInfrastructure(builder.Configuration);
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = authority;
        options.Audience = audience;
        options.RequireHttpsMetadata = builder.Configuration.GetValue(
            "Jwt:RequireHttpsMetadata",
            true);
    });
builder.Services.AddAuthorization();
builder.Services.AddShopFlowHealthChecks();
builder.Services.AddHealthChecks()
    .AddCheck<CatalogDatabaseHealthCheck>("catalog-database", tags: ["ready"]);

var app = builder.Build();

if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Database:ApplyMigrations"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<CatalogDbContext>()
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
app.MapProductEndpoints();
app.MapShopFlowHealthChecks();
app.Run();

public partial class Program { }
