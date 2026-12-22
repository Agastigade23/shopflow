namespace Order.Application.Contracts;

public sealed record CatalogProduct(
    string Id,
    string Name,
    decimal Price,
    string Currency,
    string? ImageUrl,
    int InStock);
