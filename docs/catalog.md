# Catalog Service

The Catalog API owns the `catalog` PostgreSQL database and serves public product reads
plus JWT-protected create, replace, and delete operations. Its public routes are under
`/api/catalog/products`; the service listens on port 8080 in Docker and is exposed on
`http://localhost:8082` for local diagnostics.

The initial migration seeds the eight storefront products. Search is case-insensitive
across product name and description; category matching is also case-insensitive.

## Cache behavior

Catalog snapshots are cached in Redis for five minutes by default. Create, update, and
delete invalidate the snapshot. If Redis is unavailable, the service logs a warning and
reads from PostgreSQL; cache population/invalidation are skipped and TTL limits stale
entries after a Redis outage. Configure `CATALOG_CACHE_TTL_SECONDS` to change the TTL.

## Local development and migrations

`docker compose up -d --build` starts the API after PostgreSQL, Redis, and Identity are
healthy. Development startup applies EF migrations. The gateway makes product `GET`
routes public and requires a valid Identity JWT for writes.

Outside Development, apply migrations as a deployment step:

```powershell
$env:ConnectionStrings__CatalogDb = "<catalog database connection string>"
dotnet tool restore
dotnet tool run dotnet-ef migrations bundle --project src\services\catalog\Catalog.Infrastructure\Catalog.Infrastructure.csproj --startup-project src\services\catalog\Catalog.Infrastructure\Catalog.Infrastructure.csproj --context CatalogDbContext
```

Apply the generated bundle before starting the new API version. The repository-local
EF tool is pinned in `dotnet-tools.json`.
