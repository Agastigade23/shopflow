namespace Order.Domain;

public sealed class OrderLine
{
    private OrderLine()
    {
    }

    public Guid Id { get; private set; }
    public Guid OrderId { get; private set; }
    public string ProductId { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public decimal UnitPrice { get; private set; }
    public int Quantity { get; private set; }
    public decimal LineTotal { get; private set; }
    public string? ImageUrl { get; private set; }

    public static OrderLine Create(
        string productId,
        string name,
        decimal unitPrice,
        int quantity,
        string? imageUrl)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(productId);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        ArgumentOutOfRangeException.ThrowIfNegative(unitPrice);

        return new OrderLine
        {
            Id = Guid.NewGuid(),
            ProductId = productId,
            Name = name,
            UnitPrice = unitPrice,
            Quantity = quantity,
            LineTotal = decimal.Round(unitPrice * quantity, 2, MidpointRounding.ToEven),
            ImageUrl = imageUrl,
        };
    }
}
