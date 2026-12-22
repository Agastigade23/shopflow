using System.Text.Json;
using Catalog.Application.Abstractions;
using Catalog.Application.Contracts;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace Catalog.Infrastructure.Caching;

public sealed class RedisProductCache(
    IDistributedCache distributedCache,
    TimeSpan timeToLive,
    ILogger<RedisProductCache> logger) : IProductCache
{
    private const string CatalogKey = "catalog:products:v1";

    public async Task<IReadOnlyList<ProductResponse>?> GetCatalogAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            var value = await distributedCache.GetAsync(CatalogKey, cancellationToken);
            return value is null
                ? null
                : JsonSerializer.Deserialize<List<ProductResponse>>(value);
        }
        catch (JsonException exception)
        {
            logger.LogWarning(exception, "Ignoring invalid cached product catalog.");
            return null;
        }
        catch (Exception exception) when (IsCacheUnavailable(exception))
        {
            logger.LogWarning(exception, "Redis is unavailable; loading products from PostgreSQL.");
            return null;
        }
    }

    public async Task SetCatalogAsync(
        IReadOnlyList<ProductResponse> products,
        CancellationToken cancellationToken)
    {
        try
        {
            await distributedCache.SetAsync(
                CatalogKey,
                JsonSerializer.SerializeToUtf8Bytes(products),
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = timeToLive },
                cancellationToken);
        }
        catch (Exception exception) when (IsCacheUnavailable(exception))
        {
            logger.LogWarning(exception, "Redis is unavailable; skipping product cache population.");
        }
    }

    public async Task InvalidateCatalogAsync(CancellationToken cancellationToken)
    {
        try
        {
            await distributedCache.RemoveAsync(CatalogKey, cancellationToken);
        }
        catch (Exception exception) when (IsCacheUnavailable(exception))
        {
            logger.LogWarning(exception, "Redis is unavailable; catalog cache will expire by TTL.");
        }
    }

    private static bool IsCacheUnavailable(Exception exception) =>
        exception is RedisException or TimeoutException;
}
