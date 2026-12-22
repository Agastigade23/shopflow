namespace Catalog.Domain.Entities;

public sealed class Product
{
    private Product()
    {
    }

    private Product(
        string id,
        string name,
        string description,
        string category,
        decimal price,
        string currency,
        string? imageUrl,
        int inStock)
    {
        Id = id;
        Update(name, description, category, price, currency, imageUrl, inStock);
    }

    public string Id { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public string Category { get; private set; } = null!;
    public decimal Price { get; private set; }
    public string Currency { get; private set; } = null!;
    public string? ImageUrl { get; private set; }
    public int InStock { get; private set; }

    public static Product Create(
        string id,
        string name,
        string description,
        string category,
        decimal price,
        string currency,
        string? imageUrl,
        int inStock)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        return new Product(id, name, description, category, price, currency, imageUrl, inStock);
    }

    public void Update(
        string name,
        string description,
        string category,
        decimal price,
        string currency,
        string? imageUrl,
        int inStock)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(category);
        ArgumentOutOfRangeException.ThrowIfNegative(price);
        ArgumentOutOfRangeException.ThrowIfNegative(inStock);
        if (currency.Length != 3 || currency.Any(character => !char.IsAsciiLetter(character)))
        {
            throw new ArgumentException("Currency must be a three-letter ISO code.", nameof(currency));
        }

        Name = name.Trim();
        Description = description.Trim();
        Category = category.Trim();
        Price = price;
        Currency = currency.ToUpperInvariant();
        ImageUrl = string.IsNullOrWhiteSpace(imageUrl) ? null : imageUrl.Trim();
        InStock = inStock;
    }
}
