using System.ComponentModel.DataAnnotations;

namespace Order.Application.Contracts;

/// <summary>Payload for placing an order.</summary>
public sealed record CreateOrderRequest
{
    /// <summary>Products and quantities to purchase.</summary>
    [Required, MinLength(1), MaxLength(50)]
    public required IReadOnlyList<CreateOrderItemRequest> Items { get; init; }

    /// <summary>Address where the order should be delivered.</summary>
    [Required]
    public required ShippingAddressRequest ShippingAddress { get; init; }
}

/// <summary>A product and quantity requested in an order.</summary>
public sealed record CreateOrderItemRequest
{
    /// <summary>Catalog product identifier.</summary>
    [Required, StringLength(64, MinimumLength = 1)]
    public required string ProductId { get; init; }

    /// <summary>Number of units to order.</summary>
    [Range(1, 99)]
    public required int Quantity { get; init; }
}

/// <summary>Delivery address supplied when placing an order.</summary>
public sealed record ShippingAddressRequest
{
    /// <summary>Recipient name.</summary>
    [Required, StringLength(200)]
    public required string Name { get; init; }

    /// <summary>Primary street address.</summary>
    [Required, StringLength(200)]
    public required string AddressLine1 { get; init; }

    /// <summary>Optional secondary street address.</summary>
    [StringLength(200)]
    public string? AddressLine2 { get; init; }

    /// <summary>City or locality.</summary>
    [Required, StringLength(100)]
    public required string City { get; init; }

    /// <summary>State, province, or region.</summary>
    [Required, StringLength(100)]
    public required string Region { get; init; }

    /// <summary>Postal or ZIP code.</summary>
    [Required, StringLength(32)]
    public required string PostalCode { get; init; }

    /// <summary>Country name or code.</summary>
    [Required, StringLength(100)]
    public required string Country { get; init; }
}
