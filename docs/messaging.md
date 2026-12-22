# Shared messaging

Services register the shared transport helper with `AddShopFlowMessaging(builder.Configuration)`.
Set `Messaging:Provider` to `RabbitMq`, `AwsSnsSqs`, `AzureServiceBus`, or `Kafka`.
Transport-specific options are bound from the same `Messaging` configuration section; credentials
should come from environment variables or a secret store, not source control.

Example local RabbitMQ configuration:

```json
{
  "Messaging": {
    "Provider": "RabbitMq",
    "RabbitMqHost": "localhost",
    "RabbitMqVirtualHost": "/"
  }
}
```

The helper validates the selected provider's required settings at startup. Bus consumers are
registered through the optional bus callback. Kafka consumers and topic endpoints are registered
through the rider and endpoint callbacks; the endpoint callback receives the configured
`KafkaConsumerGroup`. Kafka uses an in-memory MassTransit bus to host its rider.

The shared messaging packages use MassTransit 8.5.12 (Apache-2.0). MassTransit 9+
requires a separate commercial license, so upgrading past v8 requires an explicit
license decision and runtime key configuration.

Integration events live in `ShopFlow.Contracts` and include event, correlation, occurrence-time,
and version metadata. Outbox configuration and idempotent service consumers are added with the
services that use them.
