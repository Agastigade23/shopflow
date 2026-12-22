using Catalog.Application.Abstractions;
using Catalog.Infrastructure.Caching;
using Catalog.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Catalog.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddCatalogInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("CatalogDb");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("ConnectionStrings:CatalogDb is required.");
        }

        var redisConnection = configuration.GetConnectionString("Redis");
        if (string.IsNullOrWhiteSpace(redisConnection))
        {
            throw new InvalidOperationException("ConnectionStrings:Redis is required.");
        }

        var ttlSeconds = configuration.GetValue("Cache:ProductTtlSeconds", 300);
        if (ttlSeconds < 1)
        {
            throw new InvalidOperationException("Cache:ProductTtlSeconds must be positive.");
        }

        services.AddDbContext<CatalogDbContext>(options => options.UseNpgsql(connectionString));
        services.AddStackExchangeRedisCache(options => options.Configuration = redisConnection);
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddSingleton<IProductCache>(serviceProvider =>
            new RedisProductCache(
                serviceProvider.GetRequiredService<Microsoft.Extensions.Caching.Distributed.IDistributedCache>(),
                TimeSpan.FromSeconds(ttlSeconds),
                serviceProvider.GetRequiredService<Microsoft.Extensions.Logging.ILogger<RedisProductCache>>()));
        return services;
    }
}
