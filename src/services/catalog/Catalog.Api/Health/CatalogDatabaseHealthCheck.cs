using Catalog.Infrastructure.Persistence;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Catalog.Api.Health;

public sealed class CatalogDatabaseHealthCheck(CatalogDbContext dbContext) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var isReachable = await dbContext.Database.CanConnectAsync(cancellationToken);
        return isReachable
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("The catalog database is unavailable.");
    }
}
