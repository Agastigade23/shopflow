using System.Net.Http.Json;
using Order.Application.Abstractions;
using Order.Application.Contracts;

namespace Order.Infrastructure;

public sealed class CatalogProductClient(HttpClient httpClient) : ICatalogProductClient
{
    public async Task<IReadOnlyList<CatalogProduct>> GetProductsAsync(
        CancellationToken cancellationToken)
    {
        var products = await httpClient.GetFromJsonAsync<CatalogProductResponse[]>(
            "catalog/products",
            cancellationToken);

        return products?.Select(product => new CatalogProduct(
            product.Id,
            product.Name,
            product.Price,
            product.Currency,
            product.ImageUrl,
            product.InStock)).ToArray()
            ?? throw new InvalidOperationException("Catalog returned an empty response.");
    }

    private sealed record CatalogProductResponse(
        string Id,
        string Name,
        decimal Price,
        string Currency,
        string? ImageUrl,
        int InStock);
}
