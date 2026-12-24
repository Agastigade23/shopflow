using Order.Application.Contracts;

namespace Order.Application.Abstractions;

public interface IOrderService
{
    Task<IReadOnlyList<OrderResponse>> ListAsync(Guid userId, CancellationToken cancellationToken);
    Task<OrderResponse?> GetAsync(Guid orderId, Guid userId, CancellationToken cancellationToken);
    Task<OrderResponse> CreateAsync(
        Guid userId,
        CreateOrderRequest request,
        CancellationToken cancellationToken, string? customerEmail = null, string? customerPhone = null);
}
