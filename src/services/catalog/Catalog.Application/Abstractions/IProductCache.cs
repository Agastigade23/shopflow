using Catalog.Application.Contracts;

namespace Catalog.Application.Abstractions;

public interface IProductCache
{
    Task<IReadOnlyList<ProductResponse>?> GetCatalogAsync(CancellationToken cancellationToken);
    Task SetCatalogAsync(
        IReadOnlyList<ProductResponse> products,
        CancellationToken cancellationToken);
    Task InvalidateCatalogAsync(CancellationToken cancellationToken);
}
