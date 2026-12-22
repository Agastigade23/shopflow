using Payment.Domain;

namespace Payment.Application.Abstractions;

public interface IPaymentRepository
{
    Task<bool> ExistsForOrderAsync(Guid orderId, CancellationToken cancellationToken);
    void Add(PaymentTransaction payment);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
