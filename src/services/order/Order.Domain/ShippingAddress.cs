namespace Order.Domain;

public sealed class ShippingAddress
{
    private ShippingAddress()
    {
    }

    public string Name { get; private set; } = string.Empty;
    public string AddressLine1 { get; private set; } = string.Empty;
    public string? AddressLine2 { get; private set; }
    public string City { get; private set; } = string.Empty;
    public string Region { get; private set; } = string.Empty;
    public string PostalCode { get; private set; } = string.Empty;
    public string Country { get; private set; } = string.Empty;

    public static ShippingAddress Create(
        string name,
        string addressLine1,
        string? addressLine2,
        string city,
        string region,
        string postalCode,
        string country)
    {
        return new ShippingAddress
        {
            Name = Required(name, nameof(name)),
            AddressLine1 = Required(addressLine1, nameof(addressLine1)),
            AddressLine2 = string.IsNullOrWhiteSpace(addressLine2) ? null : addressLine2.Trim(),
            City = Required(city, nameof(city)),
            Region = Required(region, nameof(region)),
            PostalCode = Required(postalCode, nameof(postalCode)),
            Country = Required(country, nameof(country)),
        };
    }

    private static string Required(string value, string parameterName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, parameterName);
        return value.Trim();
    }
}
