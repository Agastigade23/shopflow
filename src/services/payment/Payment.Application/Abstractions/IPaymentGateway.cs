namespace Payment.Application.Abstractions;

/// <summary>The external payment provider. The local implementation is a simulation.</summary>
public interface IPaymentGateway
{
    Task<PaymentGatewayResult> ChargeAsync(
        PaymentGatewayRequest request,
        CancellationToken cancellationToken);
}

public sealed record PaymentGatewayRequest(Guid OrderId, decimal Amount, string Currency);

public sealed record PaymentGatewayResult(bool Succeeded, string? FailureReason)
{
    public static PaymentGatewayResult Approved { get; } = new(true, null);

    public static PaymentGatewayResult Declined(string reason) => new(false, reason);
}
