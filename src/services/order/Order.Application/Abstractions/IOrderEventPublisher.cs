using ShopFlow.Contracts;

namespace Order.Application.Abstractions;

public interface IOrderEventPublisher
{
    Task PublishOrderCreatedAsync(OrderCreated message, CancellationToken cancellationToken);
}
