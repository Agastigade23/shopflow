using Microsoft.EntityFrameworkCore;
using Order.Application.Abstractions;
using Order.Domain;

namespace Order.Infrastructure.Persistence;

public sealed class OrderRepository(OrderDbContext dbContext) : IOrderRepository
{
    public Task<Order.Domain.Order?> GetLatestByUserAsync(Guid userId, CancellationToken cancellationToken) =>
        dbContext.Orders.AsNoTracking().Where(order => order.UserId == userId)
            .OrderByDescending(order => order.CreatedAt).FirstOrDefaultAsync(cancellationToken);

    public void Add(Order.Domain.Order order) => dbContext.Orders.Add(order);

    public async Task<IReadOnlyList<Order.Domain.Order>> ListByUserAsync(
        Guid userId,
        CancellationToken cancellationToken) =>
        await dbContext.Orders
            .AsNoTracking()
            .Where(order => order.UserId == userId)
            .OrderByDescending(order => order.CreatedAt)
            .Include(order => order.Items)
            .ToListAsync(cancellationToken);

    public Task<Order.Domain.Order?> GetForUserAsync(
        Guid orderId,
        Guid userId,
        CancellationToken cancellationToken) =>
        dbContext.Orders
            .AsNoTracking()
            .Include(order => order.Items)
            .FirstOrDefaultAsync(
                order => order.Id == orderId && order.UserId == userId,
                cancellationToken);

    public Task<Order.Domain.Order?> GetForPaymentAsync(
        Guid orderId,
        CancellationToken cancellationToken) =>
        dbContext.Orders
            .Include(order => order.Items)
            .FirstOrDefaultAsync(order => order.Id == orderId, cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
