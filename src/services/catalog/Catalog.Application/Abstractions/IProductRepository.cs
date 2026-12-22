using Catalog.Domain.Entities;

namespace Catalog.Application.Abstractions;

public interface IProductRepository
{
    Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken);
    Task AddAsync(Product product, CancellationToken cancellationToken);
    Task<Product?> UpdateAsync(Product product, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(string productId, CancellationToken cancellationToken);
}
