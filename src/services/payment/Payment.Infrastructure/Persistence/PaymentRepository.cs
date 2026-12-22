using Microsoft.EntityFrameworkCore;
using Payment.Application.Abstractions;
using Payment.Domain;

namespace Payment.Infrastructure.Persistence;

public sealed class PaymentRepository(PaymentDbContext dbContext) : IPaymentRepository
{
    public Task<bool> ExistsForOrderAsync(Guid orderId, CancellationToken cancellationToken) =>
        dbContext.Payments
            .AsNoTracking()
            .AnyAsync(payment => payment.OrderId == orderId, cancellationToken);

    public void Add(PaymentTransaction payment) => dbContext.Payments.Add(payment);

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
