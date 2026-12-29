using Identity.Application.Abstractions;
using Identity.Application.Services;
using Identity.Api.Endpoints;
using Identity.Api.Health;
using Identity.Api.Middleware;
using Identity.Infrastructure;
using Identity.Infrastructure.Persistence;
using Identity.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using ShopFlow.BuildingBlocks.Health;

var builder = WebApplication.CreateBuilder(args);

var accessTokenMinutes = builder.Configuration.GetValue("Jwt:AccessTokenMinutes", 15);
var refreshTokenDays = builder.Configuration.GetValue("Jwt:RefreshTokenDays", 7);
if (accessTokenMinutes < 1 || refreshTokenDays < 1)
{
    throw new InvalidOperationException("JWT token lifetimes must be positive.");
}

var signingKeyProvider = new JwtSigningKeyProvider(
    builder.Configuration["Jwt:Issuer"]
        ?? throw new InvalidOperationException("Jwt:Issuer is required."),
    builder.Configuration["Jwt:Audience"]
        ?? throw new InvalidOperationException("Jwt:Audience is required."),
    builder.Configuration["Jwt:SigningKeyPath"],
    builder.Environment.IsDevelopment());

builder.Services.AddOpenApi();
builder.Services.AddValidation();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<IdentityExceptionHandler>();
builder.Services.AddIdentityInfrastructure(builder.Configuration);
builder.Services.AddSingleton(signingKeyProvider);
builder.Services.AddSingleton<IAccessTokenIssuer>(signingKeyProvider);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IIdentityService>(services =>
    new IdentityService(
        services.GetRequiredService<IIdentityRepository>(),
        services.GetRequiredService<IPasswordHashingService>(),
        services.GetRequiredService<IAccessTokenIssuer>(),
        services.GetRequiredService<TimeProvider>(),
        TimeSpan.FromMinutes(accessTokenMinutes),
        TimeSpan.FromDays(refreshTokenDays)));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = signingKeyProvider.CreateValidationParameters();
    });
builder.Services.AddAuthorization();
builder.Services.AddShopFlowHealthChecks();
builder.Services.AddHealthChecks()
    .AddCheck<IdentityDatabaseHealthCheck>("identity-database", tags: ["ready"]);

var app = builder.Build();

if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Database:ApplyMigrations"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<IdentityDbContext>()
        .Database.MigrateAsync();
}

app.Use(async (context, next) =>
{
    const string headerName = "X-Correlation-ID";
    var incomingId = context.Request.Headers[headerName].ToString();
    var correlationId = Guid.TryParse(incomingId, out var parsedId)
        ? parsedId.ToString("D")
        : Guid.NewGuid().ToString("D");

    context.Request.Headers[headerName] = correlationId;
    context.Response.OnStarting(() =>
    {
        context.Response.Headers[headerName] = correlationId;
        return Task.CompletedTask;
    });

    using (app.Logger.BeginScope("CorrelationId: {CorrelationId}", correlationId))
    {
        await next();
    }
});
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapAuthEndpoints();
app.MapOpenIdEndpoints();
app.MapShopFlowHealthChecks();
app.Run();

public partial class Program { }
