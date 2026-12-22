using MassTransit;
using Order.Application.Abstractions;
using ShopFlow.Contracts;

namespace Order.Infrastructure.Messaging;

public sealed class OrderEventPublisher(IPublishEndpoint publishEndpoint) : IOrderEventPublisher
{
    public Task PublishOrderCreatedAsync(
        OrderCreated message,
        CancellationToken cancellationToken) =>
        publishEndpoint.Publish(message, cancellationToken);
}
