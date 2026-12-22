using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MassTransit;
using MassTransit.KafkaIntegration;

namespace ShopFlow.BuildingBlocks.Messaging;

public static class ShopFlowMessagingExtensions
{
    public static IServiceCollection AddShopFlowMessaging(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<IBusRegistrationConfigurator>? configureBus = null,
        Action<IRiderRegistrationConfigurator>? configureKafkaRider = null,
        Action<IRiderRegistrationContext, IKafkaFactoryConfigurator, string>? configureKafkaEndpoints = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var section = configuration.GetSection(MessagingOptions.SectionName);
        var options = section.Get<MessagingOptions>() ?? new MessagingOptions();
        ValidateOrThrow(options);

        services.AddOptions<MessagingOptions>()
            .Bind(section)
            .Validate(static value => Validate(value) is null, "Messaging configuration is invalid.")
            .ValidateOnStart();

        services.AddMassTransit(registration =>
        {
            configureBus?.Invoke(registration);

            switch (options.Provider)
            {
                case MessagingProvider.RabbitMq:
                    registration.UsingRabbitMq((context, bus) =>
                    {
                        bus.Host(
                            options.RabbitMqHost,
                            options.RabbitMqPort,
                            options.RabbitMqVirtualHost,
                            host =>
                        {
                            if (!string.IsNullOrWhiteSpace(options.RabbitMqUsername))
                            {
                                host.Username(options.RabbitMqUsername);
                            }

                            if (!string.IsNullOrWhiteSpace(options.RabbitMqPassword))
                            {
                                host.Password(options.RabbitMqPassword);
                            }
                        });
                        bus.ConfigureEndpoints(context);
                    });
                    break;

                case MessagingProvider.AwsSnsSqs:
                    registration.UsingAmazonSqs((context, bus) =>
                    {
                        bus.Host(options.AwsRegion, host =>
                        {
                            if (!string.IsNullOrWhiteSpace(options.AwsAccessKey) &&
                                !string.IsNullOrWhiteSpace(options.AwsSecretKey))
                            {
                                host.AccessKey(options.AwsAccessKey);
                                host.SecretKey(options.AwsSecretKey);
                            }
                        });
                        bus.ConfigureEndpoints(context);
                    });
                    break;

                case MessagingProvider.AzureServiceBus:
                    registration.UsingAzureServiceBus((context, bus) =>
                    {
                        bus.Host(options.AzureServiceBusConnectionString);
                        bus.ConfigureEndpoints(context);
                    });
                    break;

                case MessagingProvider.Kafka:
                    registration.UsingInMemory();
                    registration.AddRider(rider =>
                    {
                        configureKafkaRider?.Invoke(rider);
                        rider.UsingKafka((context, kafka) =>
                        {
                            kafka.Host(options.KafkaBrokers);
                            configureKafkaEndpoints?.Invoke(context, kafka, options.KafkaConsumerGroup);
                        });
                    });
                    break;

                default:
                    throw new InvalidOperationException(
                        $"Unsupported messaging provider '{options.Provider}'.");
            }
        });

        return services;
    }

    private static void ValidateOrThrow(MessagingOptions options)
    {
        var error = Validate(options);
        if (error is not null)
        {
            throw new InvalidOperationException(error);
        }
    }

    private static string? Validate(MessagingOptions options)
    {
        if (!Enum.IsDefined(options.Provider))
        {
            return $"Messaging:Provider '{options.Provider}' is not supported.";
        }

        return options.Provider switch
        {
            MessagingProvider.RabbitMq when
                string.IsNullOrWhiteSpace(options.RabbitMqHost) ||
                string.IsNullOrWhiteSpace(options.RabbitMqVirtualHost) ||
                options.RabbitMqPort is 0 =>
                    "Messaging:RabbitMqHost, Messaging:RabbitMqPort, and Messaging:RabbitMqVirtualHost are required.",
            MessagingProvider.RabbitMq when
                string.IsNullOrWhiteSpace(options.RabbitMqUsername) !=
                string.IsNullOrWhiteSpace(options.RabbitMqPassword) =>
                    "Messaging RabbitMQ username and password must be set together.",
            MessagingProvider.AwsSnsSqs when string.IsNullOrWhiteSpace(options.AwsRegion) =>
                "Messaging:AwsRegion is required.",
            MessagingProvider.AwsSnsSqs when
                string.IsNullOrWhiteSpace(options.AwsAccessKey) !=
                string.IsNullOrWhiteSpace(options.AwsSecretKey) =>
                    "Messaging AWS access key and secret key must be set together.",
            MessagingProvider.AzureServiceBus when
                string.IsNullOrWhiteSpace(options.AzureServiceBusConnectionString) =>
                    "Messaging:AzureServiceBusConnectionString is required.",
            MessagingProvider.Kafka when
                string.IsNullOrWhiteSpace(options.KafkaBrokers) ||
                string.IsNullOrWhiteSpace(options.KafkaConsumerGroup) =>
                    "Messaging Kafka brokers and consumer group are required.",
            _ => null,
        };
    }
}
