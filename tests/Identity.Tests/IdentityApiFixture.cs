using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

namespace Identity.Tests;

public sealed class IdentityApiFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("identity_tests")
        .WithUsername("identity_tests")
        .WithPassword("identity_tests")
        .Build();
    private readonly Dictionary<string, string?> _originalEnvironment = new();

    public IdentityApiFactory Factory { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _database.StartAsync();
        SetEnvironmentVariable("ConnectionStrings__IdentityDb", _database.GetConnectionString());
        SetEnvironmentVariable("Jwt__Issuer", "https://identity.test");
        SetEnvironmentVariable("Jwt__Audience", "shopflow.api");
        SetEnvironmentVariable("Jwt__SigningKeyPath", "");
        Factory = new IdentityApiFactory();
    }

    public async Task DisposeAsync()
    {
        if (Factory is not null)
        {
            await Factory.DisposeAsync();
        }

        await _database.DisposeAsync();
        foreach (var (name, value) in _originalEnvironment)
        {
            Environment.SetEnvironmentVariable(name, value);
        }
    }

    private void SetEnvironmentVariable(string name, string? value)
    {
        _originalEnvironment[name] = Environment.GetEnvironmentVariable(name);
        Environment.SetEnvironmentVariable(name, value);
    }
}

public sealed class IdentityApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
    }
}
