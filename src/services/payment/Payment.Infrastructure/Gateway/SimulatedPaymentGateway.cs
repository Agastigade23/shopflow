using Microsoft.Extensions.Options;
using Payment.Application.Abstractions;

namespace Payment.Infrastructure.Gateway;

public sealed class SimulatedPaymentGateway(IOptions<SimulatedPaymentOptions> options) : IPaymentGateway
{
    public async Task<PaymentGatewayResult> ChargeAsync(
        PaymentGatewayRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var settings = options.Value;

        if (settings.ProcessingDelayMs > 0)
        {
            await Task.Delay(settings.ProcessingDelayMs, cancellationToken);
        }

        if (request.Amount > settings.DeclineAboveAmount)
        {
            return PaymentGatewayResult.Declined("The amount exceeds the simulated card limit.");
        }

        if (settings.FailureRate > 0d && Random.Shared.NextDouble() < settings.FailureRate)
        {
            return PaymentGatewayResult.Declined("The simulated card issuer declined the payment.");
        }

        return PaymentGatewayResult.Approved;
    }
}
