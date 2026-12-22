using Microsoft.Extensions.Diagnostics.HealthChecks;
using Order.Infrastructure.Persistence;

namespace Order.Api.Health;

public sealed class OrderDatabaseHealthCheck(OrderDbContext dbContext) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var canConnect = await dbContext.Database.CanConnectAsync(cancellationToken);
        return canConnect
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("Order database is unavailable.");
    }
}
