using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Payment.Application.Abstractions;
using Payment.Infrastructure.Gateway;
using Payment.Infrastructure.Messaging;
using Payment.Infrastructure.Persistence;
using ShopFlow.BuildingBlocks.Messaging;

namespace Payment.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddPaymentInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("PaymentDb");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("ConnectionStrings:PaymentDb is required.");
        }

        services.AddDbContext<PaymentDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IPaymentRepository, PaymentRepository>();

        services.AddOptions<SimulatedPaymentOptions>()
            .Bind(configuration.GetSection(SimulatedPaymentOptions.SectionName))
            .Validate(static options => options.IsValid(), "Payment:Simulation configuration is invalid.")
            .ValidateOnStart();
        services.AddScoped<IPaymentGateway, SimulatedPaymentGateway>();

        services.AddShopFlowMessaging(configuration, registration =>
        {
            registration.AddConsumer<OrderCreatedConsumer>();
            registration.AddEntityFrameworkOutbox<PaymentDbContext>(outbox =>
            {
                outbox.UsePostgres();
                outbox.UseBusOutbox();
            });
            registration.AddConfigureEndpointsCallback((context, _, endpoint) =>
            {
                endpoint.UseMessageRetry(retry =>
                    retry.Exponential(5, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(5)));
                endpoint.UseEntityFrameworkOutbox<PaymentDbContext>(context);
            });
        });

        return services;
    }
}
