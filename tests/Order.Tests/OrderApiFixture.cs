using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Order.Application.Abstractions;
using Order.Application.Contracts;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;

namespace Order.Tests;

public sealed class OrderApiFixture : IAsyncLifetime
{
    private const string RabbitUser = "order_tests";
    private const string RabbitPassword = "order_tests";

    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("orders_tests")
        .WithUsername("orders_tests")
        .WithPassword("orders_tests")
        .Build();
    private readonly RabbitMqContainer _rabbitMq = new RabbitMqBuilder("rabbitmq:4-management-alpine")
        .WithUsername(RabbitUser)
        .WithPassword(RabbitPassword)
        .Build();
    private readonly Dictionary<string, string?> _originalEnvironment = new();

    public OrderApiFactory Factory { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await Task.WhenAll(_database.StartAsync(), _rabbitMq.StartAsync());
        var rabbitAddress = new Uri(_rabbitMq.GetConnectionString());
        SetEnvironmentVariable("ConnectionStrings__OrderDb", _database.GetConnectionString());
        SetEnvironmentVariable("Catalog__GatewayBaseUrl", "http://gateway.test/api/");
        SetEnvironmentVariable("Jwt__Authority", "https://identity.test");
        SetEnvironmentVariable("Jwt__Audience", "shopflow.api");
        SetEnvironmentVariable("Jwt__RequireHttpsMetadata", "false");
        SetEnvironmentVariable("Messaging__Provider", "RabbitMq");
        SetEnvironmentVariable("Messaging__RabbitMqHost", rabbitAddress.Host);
        SetEnvironmentVariable("Messaging__RabbitMqPort", rabbitAddress.Port.ToString());
        SetEnvironmentVariable("Messaging__RabbitMqVirtualHost", "/");
        SetEnvironmentVariable("Messaging__RabbitMqUsername", RabbitUser);
        SetEnvironmentVariable("Messaging__RabbitMqPassword", RabbitPassword);
        Factory = new OrderApiFactory();
    }

    public async Task DisposeAsync()
    {
        if (Factory is not null)
        {
            await Factory.DisposeAsync();
        }

        foreach (var (name, value) in _originalEnvironment)
        {
            Environment.SetEnvironmentVariable(name, value);
        }

        await _rabbitMq.DisposeAsync();
        await _database.DisposeAsync();
    }

    public Task StopRabbitMqAsync() => _rabbitMq.StopAsync();
    public Task StartRabbitMqAsync() => _rabbitMq.StartAsync();

    private void SetEnvironmentVariable(string name, string? value)
    {
        _originalEnvironment[name] = Environment.GetEnvironmentVariable(name);
        Environment.SetEnvironmentVariable(name, value);
    }
}

[CollectionDefinition(Name)]
public sealed class OrderIntegrationCollection : ICollectionFixture<OrderApiFixture>
{
    public const string Name = "Order integration";
}

public sealed class OrderApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ICatalogProductClient>();
            services.AddSingleton<ICatalogProductClient, FakeCatalogProductClient>();
            services.RemoveAll<IAuthenticationSchemeProvider>();
            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = "OrderTest";
                options.DefaultChallengeScheme = "OrderTest";
                options.DefaultScheme = "OrderTest";
            }).AddScheme<AuthenticationSchemeOptions, OrderTestAuthHandler>("OrderTest", _ => { });
        });
    }
}

public sealed class FakeCatalogProductClient : ICatalogProductClient
{
    private static readonly IReadOnlyList<CatalogProduct> Products =
    [
        new("studio-headphones", "Studio Headphones", 148m, "USD", null, 18),
        new("trail-bottle", "Trail Bottle", 38m, "USD", null, 1),
    ];

    public Task<IReadOnlyList<CatalogProduct>> GetProductsAsync(CancellationToken cancellationToken) =>
        Task.FromResult(Products);
}

public sealed class OrderTestAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    private static readonly IReadOnlyDictionary<string, string> UserIds =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["order-user-1"] = "10000000-0000-0000-0000-000000000001",
            ["order-user-2"] = "10000000-0000-0000-0000-000000000002",
        };

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var token = Request.Headers.Authorization.ToString().Replace("Bearer ", string.Empty);
        if (!UserIds.TryGetValue(token, out var userId))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var identity = new ClaimsIdentity([new Claim("sub", userId)], Scheme.Name);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
