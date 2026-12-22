using Order.Application.Contracts;

namespace Order.Application.Abstractions;

public interface ICatalogProductClient
{
    Task<IReadOnlyList<CatalogProduct>> GetProductsAsync(CancellationToken cancellationToken);
}
