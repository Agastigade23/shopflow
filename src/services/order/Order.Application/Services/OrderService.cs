using Order.Application.Abstractions;
using Order.Application.Contracts;
using Order.Application.Exceptions;
using Order.Domain;
using ShopFlow.Contracts;

namespace Order.Application.Services;

public sealed class OrderService(
    IOrderRepository orders,
    ICatalogProductClient catalog,
    IOrderEventPublisher events,
    TimeProvider timeProvider) : IOrderService
{
    public async Task<IReadOnlyList<OrderResponse>> ListAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var userOrders = await orders.ListByUserAsync(userId, cancellationToken);
        return userOrders.Select(Map).ToArray();
    }

    public async Task<OrderResponse?> GetAsync(
        Guid orderId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var order = await orders.GetForUserAsync(orderId, userId, cancellationToken);
        return order is null ? null : Map(order);
    }

    public async Task<OrderResponse> CreateAsync(
        Guid userId,
        CreateOrderRequest request,
        CancellationToken cancellationToken, string? customerEmail = null, string? customerPhone = null)
    {
        if (request.Items.Count == 0 || request.Items.Count > 50)
        {
            throw new InvalidOrderException("An order must contain between 1 and 50 items.");
        }

        if (request.Items
            .GroupBy(item => item.ProductId, StringComparer.Ordinal)
            .Any(group => group.Count() > 1))
        {
            throw new InvalidOrderException("Each product may only appear once in an order.");
        }

        var catalogProducts = await catalog.GetProductsAsync(cancellationToken);
        var productsById = catalogProducts.ToDictionary(product => product.Id, StringComparer.Ordinal);
        var orderLines = new List<OrderLine>(request.Items.Count);
        string? currency = null;

        foreach (var requestedItem in request.Items)
        {
            if (!productsById.TryGetValue(requestedItem.ProductId, out var product))
            {
                throw new InvalidOrderException(
                    $"Product '{requestedItem.ProductId}' is no longer available.");
            }

            if (product.InStock < requestedItem.Quantity)
            {
                throw new OutOfStockException(
                    $"There is not enough stock for '{product.Name}'.");
            }

            if (string.IsNullOrWhiteSpace(product.Currency) ||
                (currency is not null &&
                 !string.Equals(currency, product.Currency, StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidOrderException("All products in an order must use the same currency.");
            }

            currency ??= product.Currency;
            orderLines.Add(OrderLine.Create(
                product.Id,
                product.Name,
                product.Price,
                requestedItem.Quantity,
                product.ImageUrl));
        }

        var address = ShippingAddress.Create(
            request.ShippingAddress.Name,
            request.ShippingAddress.AddressLine1,
            request.ShippingAddress.AddressLine2,
            request.ShippingAddress.City,
            request.ShippingAddress.Region,
            request.ShippingAddress.PostalCode,
            request.ShippingAddress.Country);
        var order = Order.Domain.Order.Create(
            userId,
            orderLines,
            address,
            timeProvider.GetUtcNow(),
            currency!);

        orders.Add(order);
        await events.PublishOrderCreatedAsync(new OrderCreated
        {
            OrderId = order.Id,
            UserId = order.UserId,
            CustomerEmail = customerEmail,
            CustomerPhone = customerPhone,
            ShippingAddress = new OrderShippingAddress
            {
                Name = address.Name,
                AddressLine1 = address.AddressLine1,
                AddressLine2 = address.AddressLine2,
                City = address.City,
                Region = address.Region,
                PostalCode = address.PostalCode,
                Country = address.Country
            },
            Total = order.Total,
            Currency = order.Currency,
            Items = order.Items.Select(item => new ShopFlow.Contracts.OrderItem
            {
                ProductId = item.ProductId,
                Name = item.Name,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice,
            }).ToArray(),
        }, cancellationToken);
        await orders.SaveChangesAsync(cancellationToken);
        return Map(order);
    }

    private static OrderResponse Map(Order.Domain.Order order) =>
        new(
            order.Id,
            order.UserId,
            order.Status,
            order.Items.Select(item => new OrderItemResponse(
                item.ProductId,
                item.Name,
                item.UnitPrice,
                item.Quantity,
                item.LineTotal,
                item.ImageUrl)).ToArray(),
            new ShippingAddressResponse(
                order.ShippingAddress.Name,
                order.ShippingAddress.AddressLine1,
                order.ShippingAddress.AddressLine2,
                order.ShippingAddress.City,
                order.ShippingAddress.Region,
                order.ShippingAddress.PostalCode,
                order.ShippingAddress.Country),
            order.Total,
            order.Currency,
            order.CreatedAt);
}
