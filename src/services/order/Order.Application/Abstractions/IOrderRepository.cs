using DomainOrder = Order.Domain.Order;

namespace Order.Application.Abstractions;

public interface IOrderRepository
{
    void Add(DomainOrder order);
    Task<IReadOnlyList<DomainOrder>> ListByUserAsync(Guid userId, CancellationToken cancellationToken);
    Task<DomainOrder?> GetForUserAsync(Guid orderId, Guid userId, CancellationToken cancellationToken);
    Task<DomainOrder?> GetForPaymentAsync(Guid orderId, CancellationToken cancellationToken);
    Task<DomainOrder?> GetLatestByUserAsync(Guid userId, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
