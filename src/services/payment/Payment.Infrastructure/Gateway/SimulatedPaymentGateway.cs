using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Payment.Application.Abstractions;

namespace Payment.Infrastructure.Gateway;

public sealed class SimulatedPaymentGateway(
    IOptions<SimulatedPaymentOptions> options,
    ILogger<SimulatedPaymentGateway> logger) : IPaymentGateway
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

        if (settings.TestMode)
        {
            logger.LogInformation(
                "TEST PAYMENT approved for order {OrderId}: amount {Amount} {Currency}; provider charge=0; provider fee=0",
                request.OrderId,
                request.Amount,
                request.Currency);
            return PaymentGatewayResult.Approved;
        }

        if (request.Amount > settings.DeclineAboveAmount)
        {
            logger.LogInformation(
                "DUMMY PAYMENT declined for order {OrderId}: amount {Amount} exceeds limit {Limit}",
                request.OrderId,
                request.Amount,
                settings.DeclineAboveAmount);
            return PaymentGatewayResult.Declined("The amount exceeds the simulated card limit.");
        }

        if (settings.FailureRate > 0d && Random.Shared.NextDouble() < settings.FailureRate)
        {
            logger.LogInformation(
                "DUMMY PAYMENT declined for order {OrderId}: simulated issuer failure",
                request.OrderId);
            return PaymentGatewayResult.Declined("The simulated card issuer declined the payment.");
        }

        logger.LogInformation(
            "DUMMY PAYMENT approved for order {OrderId}: amount {Amount} {Currency}",
            request.OrderId,
            request.Amount,
            request.Currency);
        return PaymentGatewayResult.Approved;
    }
}
