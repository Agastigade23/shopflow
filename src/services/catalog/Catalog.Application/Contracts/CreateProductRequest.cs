using System.ComponentModel.DataAnnotations;

namespace Catalog.Application.Contracts;

/// <summary>Information required to add a catalog product.</summary>
public sealed record CreateProductRequest
{
    [Required, StringLength(200, MinimumLength = 1)]
    public required string Name { get; init; }

    [Required, StringLength(2000)]
    public required string Description { get; init; }

    [Required, StringLength(100, MinimumLength = 1)]
    public required string Category { get; init; }

    [Range(typeof(decimal), "0", "999999.99")]
    public required decimal Price { get; init; }

    [Required, RegularExpression("^[A-Za-z]{3}$")]
    public required string Currency { get; init; }

    [StringLength(2048)]
    public string? ImageUrl { get; init; }

    [Range(0, int.MaxValue)]
    public required int InStock { get; init; }
}
