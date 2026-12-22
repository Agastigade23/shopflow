using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Payment.Application.Abstractions;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;

namespace Payment.Tests;

public sealed class PaymentApiFixture : IAsyncLifetime
{
    private const string RabbitUser = "payment_tests";
    private const string RabbitPassword = "payment_tests";

    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("payments_tests")
        .WithUsername("payments_tests")
        .WithPassword("payments_tests")
        .Build();
    private readonly RabbitMqContainer _rabbitMq = new RabbitMqBuilder("rabbitmq:4-management-alpine")
        .WithUsername(RabbitUser)
        .WithPassword(RabbitPassword)
        .WithPortBinding(15672, true)
        .Build();
    private readonly Dictionary<string, string?> _originalEnvironment = new();

    public PaymentApiFactory Factory { get; private set; } = null!;
    public Uri RabbitManagementAddress =>
        new($"http://{_rabbitMq.Hostname}:{_rabbitMq.GetMappedPublicPort(15672)}");

    public async Task InitializeAsync()
    {
        await Task.WhenAll(_database.StartAsync(), _rabbitMq.StartAsync());
        var rabbitAddress = new Uri(_rabbitMq.GetConnectionString());
        SetEnvironmentVariable("ConnectionStrings__PaymentDb", _database.GetConnectionString());
        SetEnvironmentVariable("Messaging__Provider", "RabbitMq");
        SetEnvironmentVariable("Messaging__RabbitMqHost", rabbitAddress.Host);
        SetEnvironmentVariable("Messaging__RabbitMqPort", rabbitAddress.Port.ToString());
        SetEnvironmentVariable("Messaging__RabbitMqVirtualHost", "/");
        SetEnvironmentVariable("Messaging__RabbitMqUsername", RabbitUser);
        SetEnvironmentVariable("Messaging__RabbitMqPassword", RabbitPassword);
        Factory = new PaymentApiFactory();
        await WaitUntilReadyAsync();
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

    private async Task WaitUntilReadyAsync()
    {
        using var client = Factory.CreateClient();
        var deadline = DateTime.UtcNow.AddSeconds(60);
        while (DateTime.UtcNow < deadline)
        {
            try
            {
                var response = await client.GetAsync("/health/ready");
                if (response.IsSuccessStatusCode)
                {
                    // Give the receive endpoint a moment to bind its queue to the event exchange.
                    await Task.Delay(TimeSpan.FromSeconds(2));
                    return;
                }
            }
            catch (HttpRequestException)
            {
            }

            await Task.Delay(500);
        }

        throw new TimeoutException("Payment.Api did not become ready within 60 seconds.");
    }

    private void SetEnvironmentVariable(string name, string? value)
    {
        _originalEnvironment[name] = Environment.GetEnvironmentVariable(name);
        Environment.SetEnvironmentVariable(name, value);
    }
}

[CollectionDefinition(Name)]
public sealed class PaymentIntegrationCollection : ICollectionFixture<PaymentApiFixture>
{
    public const string Name = "Payment integration";
}

public sealed class PaymentApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IPaymentGateway>();
            services.AddScoped<IPaymentGateway, DeterministicPaymentGateway>();
        });
    }
}

/// <summary>Approves every charge except the one for <see cref="DeclinedAmount"/>.</summary>
public sealed class DeterministicPaymentGateway : IPaymentGateway
{
    public const decimal DeclinedAmount = 13.13m;

    public Task<PaymentGatewayResult> ChargeAsync(
        PaymentGatewayRequest request,
        CancellationToken cancellationToken) =>
        Task.FromResult(request.Amount == DeclinedAmount
            ? PaymentGatewayResult.Declined("Card declined by the test gateway.")
            : PaymentGatewayResult.Approved);
}
