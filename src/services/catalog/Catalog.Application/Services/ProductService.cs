using Catalog.Application.Abstractions;
using Catalog.Application.Contracts;
using Catalog.Domain.Entities;

namespace Catalog.Application.Services;

public sealed class ProductService(
    IProductRepository repository,
    IProductCache cache) : IProductService
{
    public async Task<IReadOnlyList<ProductResponse>> SearchAsync(
        string? search,
        string? category,
        CancellationToken cancellationToken)
    {
        var products = await GetCatalogAsync(cancellationToken);
        var searchTerm = search?.Trim();
        var categoryFilter = category?.Trim();

        return products
            .Where(product =>
                string.IsNullOrEmpty(categoryFilter) ||
                product.Category.Equals(categoryFilter, StringComparison.OrdinalIgnoreCase))
            .Where(product =>
                string.IsNullOrEmpty(searchTerm) ||
                product.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                product.Description.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))
            .ToArray();
    }

    public async Task<ProductResponse?> GetByIdAsync(
        string productId,
        CancellationToken cancellationToken) =>
        (await GetCatalogAsync(cancellationToken))
            .SingleOrDefault(product => product.Id == productId);

    public async Task<ProductResponse> CreateAsync(
        CreateProductRequest request,
        CancellationToken cancellationToken)
    {
        var product = Product.Create(
            Guid.NewGuid().ToString("N"),
            request.Name,
            request.Description,
            request.Category,
            request.Price,
            request.Currency,
            request.ImageUrl,
            request.InStock);
        await repository.AddAsync(product, cancellationToken);
        await cache.InvalidateCatalogAsync(cancellationToken);
        return ToResponse(product);
    }

    public async Task<ProductResponse?> UpdateAsync(
        string productId,
        UpdateProductRequest request,
        CancellationToken cancellationToken)
    {
        var product = Product.Create(
            productId,
            request.Name,
            request.Description,
            request.Category,
            request.Price,
            request.Currency,
            request.ImageUrl,
            request.InStock);
        var updated = await repository.UpdateAsync(product, cancellationToken);
        if (updated is null)
        {
            return null;
        }

        await cache.InvalidateCatalogAsync(cancellationToken);
        return ToResponse(updated);
    }

    public async Task<bool> DeleteAsync(string productId, CancellationToken cancellationToken)
    {
        var deleted = await repository.DeleteAsync(productId, cancellationToken);
        if (deleted)
        {
            await cache.InvalidateCatalogAsync(cancellationToken);
        }

        return deleted;
    }

    private async Task<IReadOnlyList<ProductResponse>> GetCatalogAsync(
        CancellationToken cancellationToken)
    {
        var cached = await cache.GetCatalogAsync(cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var products = (await repository.GetAllAsync(cancellationToken))
            .Select(ToResponse)
            .ToArray();
        await cache.SetCatalogAsync(products, cancellationToken);
        return products;
    }

    private static ProductResponse ToResponse(Product product) =>
        new(
            product.Id,
            product.Name,
            product.Description,
            product.Category,
            product.Price,
            product.Currency,
            product.ImageUrl,
            product.InStock);
}
