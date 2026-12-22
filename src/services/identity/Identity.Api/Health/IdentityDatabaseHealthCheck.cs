using Identity.Infrastructure.Persistence;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Identity.Api.Health;

public sealed class IdentityDatabaseHealthCheck(IdentityDbContext dbContext) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var isReachable = await dbContext.Database.CanConnectAsync(cancellationToken);
        return isReachable
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("The identity database is unavailable.");
    }
}
