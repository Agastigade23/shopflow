using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Order.Application.Abstractions;
using Order.Infrastructure.Messaging;
using Order.Infrastructure.Persistence;
using ShopFlow.BuildingBlocks.Messaging;

namespace Order.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddOrderInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("OrderDb");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("ConnectionStrings:OrderDb is required.");
        }

        var catalogBaseUrl = configuration["Catalog:GatewayBaseUrl"];
        if (!Uri.TryCreate(catalogBaseUrl, UriKind.Absolute, out var catalogUri) ||
            catalogUri.Scheme is not ("http" or "https"))
        {
            throw new InvalidOperationException("Catalog:GatewayBaseUrl must be an absolute HTTP URL.");
        }

        var baseAddress = new Uri(catalogUri.AbsoluteUri.TrimEnd('/') + "/", UriKind.Absolute);
        services.AddDbContext<OrderDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IOrderEventPublisher, OrderEventPublisher>();
        services.AddHttpClient<ICatalogProductClient, CatalogProductClient>(client =>
            client.BaseAddress = baseAddress);

        services.AddShopFlowMessaging(configuration, registration =>
        {
            registration.AddConsumer<PaymentCompletedConsumer>();
            registration.AddConsumer<PaymentFailedConsumer>();
            registration.AddEntityFrameworkOutbox<OrderDbContext>(outbox =>
            {
                outbox.UsePostgres();
                outbox.UseBusOutbox();
            });
            registration.AddConfigureEndpointsCallback((context, _, endpoint) =>
            {
                endpoint.UseMessageRetry(retry =>
                    retry.Exponential(5, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(5)));
                endpoint.UseEntityFrameworkOutbox<OrderDbContext>(context);
            });
        });

        return services;
    }
}
