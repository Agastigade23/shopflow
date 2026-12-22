namespace Catalog.Application.Contracts;

/// <summary>Product details returned by the Catalog API.</summary>
public sealed record ProductResponse(
    string Id,
    string Name,
    string Description,
    string Category,
    decimal Price,
    string Currency,
    string? ImageUrl,
    int InStock);
