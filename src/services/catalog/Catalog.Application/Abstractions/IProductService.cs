using Catalog.Application.Contracts;

namespace Catalog.Application.Abstractions;

public interface IProductService
{
    Task<IReadOnlyList<ProductResponse>> SearchAsync(
        string? search,
        string? category,
        CancellationToken cancellationToken);
    Task<ProductResponse?> GetByIdAsync(string productId, CancellationToken cancellationToken);
    Task<ProductResponse> CreateAsync(
        CreateProductRequest request,
        CancellationToken cancellationToken);
    Task<ProductResponse?> UpdateAsync(
        string productId,
        UpdateProductRequest request,
        CancellationToken cancellationToken);
    Task<bool> DeleteAsync(string productId, CancellationToken cancellationToken);
}
