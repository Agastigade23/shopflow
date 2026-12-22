using Order.Domain;

namespace Order.Application.Contracts;

/// <summary>Order details returned by the API.</summary>
public sealed record OrderResponse(
    Guid Id,
    Guid UserId,
    OrderStatus Status,
    IReadOnlyList<OrderItemResponse> Items,
    ShippingAddressResponse ShippingAddress,
    decimal Total,
    string Currency,
    DateTimeOffset CreatedAt);

/// <summary>A product snapshot belonging to an order.</summary>
public sealed record OrderItemResponse(
    string ProductId,
    string Name,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal,
    string? ImageUrl);

/// <summary>Delivery address recorded on an order.</summary>
public sealed record ShippingAddressResponse(
    string Name,
    string AddressLine1,
    string? AddressLine2,
    string City,
    string Region,
    string PostalCode,
    string Country);
