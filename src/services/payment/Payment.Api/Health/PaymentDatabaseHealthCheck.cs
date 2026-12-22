using Microsoft.Extensions.Diagnostics.HealthChecks;
using Payment.Infrastructure.Persistence;

namespace Payment.Api.Health;

public sealed class PaymentDatabaseHealthCheck(PaymentDbContext dbContext) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var canConnect = await dbContext.Database.CanConnectAsync(cancellationToken);
        return canConnect
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("Payment database is unavailable.");
    }
}
