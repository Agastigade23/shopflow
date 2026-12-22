using Catalog.Application.Abstractions;
using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Catalog.Infrastructure.Persistence;

public sealed class ProductRepository(CatalogDbContext dbContext) : IProductRepository
{
    public async Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken) =>
        await dbContext.Products.AsNoTracking()
            .OrderBy(product => product.Name)
            .ToArrayAsync(cancellationToken);

    public async Task AddAsync(Product product, CancellationToken cancellationToken)
    {
        dbContext.Products.Add(product);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<Product?> UpdateAsync(
        Product product,
        CancellationToken cancellationToken)
    {
        var existing = await dbContext.Products
            .SingleOrDefaultAsync(item => item.Id == product.Id, cancellationToken);
        if (existing is null)
        {
            return null;
        }

        existing.Update(
            product.Name,
            product.Description,
            product.Category,
            product.Price,
            product.Currency,
            product.ImageUrl,
            product.InStock);
        await dbContext.SaveChangesAsync(cancellationToken);
        return existing;
    }

    public async Task<bool> DeleteAsync(string productId, CancellationToken cancellationToken)
    {
        var deleted = await dbContext.Products
            .Where(product => product.Id == productId)
            .ExecuteDeleteAsync(cancellationToken);
        return deleted == 1;
    }
}
