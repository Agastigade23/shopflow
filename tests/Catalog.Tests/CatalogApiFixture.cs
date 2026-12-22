using System.Text.Encodings.Web;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Testcontainers.PostgreSql;
using Testcontainers.Redis;

namespace Catalog.Tests;

public sealed class CatalogApiFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("catalog_tests")
        .WithUsername("catalog_tests")
        .WithPassword("catalog_tests")
        .Build();
    private readonly RedisContainer _redis = new RedisBuilder("redis:7-alpine").Build();
    private readonly Dictionary<string, string?> _originalEnvironment = new();

    public CatalogApiFactory Factory { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _database.StartAsync();
        await _redis.StartAsync();
        SetEnvironmentVariable("ConnectionStrings__CatalogDb", _database.GetConnectionString());
        SetEnvironmentVariable("ConnectionStrings__Redis", _redis.GetConnectionString());
        SetEnvironmentVariable("Jwt__Authority", "https://identity.test");
        SetEnvironmentVariable("Jwt__Audience", "shopflow.api");
        SetEnvironmentVariable("Jwt__RequireHttpsMetadata", "false");
        Factory = new CatalogApiFactory();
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

        await _redis.DisposeAsync();
        await _database.DisposeAsync();
    }

    public Task StopRedisAsync() => _redis.StopAsync();
    public Task StartRedisAsync() => _redis.StartAsync();

    private void SetEnvironmentVariable(string name, string? value)
    {
        _originalEnvironment[name] = Environment.GetEnvironmentVariable(name);
        Environment.SetEnvironmentVariable(name, value);
    }
}

public sealed class CatalogApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IAuthenticationSchemeProvider>();
            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = "CatalogTest";
                options.DefaultChallengeScheme = "CatalogTest";
                options.DefaultScheme = "CatalogTest";
            }).AddScheme<AuthenticationSchemeOptions, CatalogTestAuthHandler>(
                "CatalogTest",
                _ => { });
        });
    }
}

public sealed class CatalogTestAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (Request.Headers.Authorization.ToString() != "Bearer catalog-test")
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, "catalog-test-user")],
            Scheme.Name);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
