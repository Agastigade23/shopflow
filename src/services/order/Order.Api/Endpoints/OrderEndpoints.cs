using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Order.Application.Abstractions;
using Order.Application.Contracts;

namespace Order.Api.Endpoints;

public static class OrderEndpoints
{
    public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var orders = endpoints.MapGroup("/orders").WithTags("Orders");
        orders.MapGet("/shipping-address", async (ClaimsPrincipal principal, IOrderRepository repository,
            CancellationToken cancellationToken) =>
        {
            if (!TryGetUserId(principal, out var userId)) return Results.Unauthorized();
            var order = await repository.GetLatestByUserAsync(userId, cancellationToken);
            return order is null ? Results.NoContent() : Results.Ok(order.ShippingAddress);
        }).RequireAuthorization();
        orders.MapGet(
                "/",
                async Task<Results<Ok<IReadOnlyList<OrderResponse>>, UnauthorizedHttpResult>>(
                    ClaimsPrincipal principal,
                    IOrderService service,
                    CancellationToken cancellationToken) =>
                {
                    if (!TryGetUserId(principal, out var userId))
                    {
                        return TypedResults.Unauthorized();
                    }

                    return TypedResults.Ok(await service.ListAsync(userId, cancellationToken));
                })
            .RequireAuthorization()
            .WithName("ListOrders")
            .WithSummary("List the current user's orders")
            .WithDescription("Returns only orders owned by the authenticated user.")
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        orders.MapPost(
                "/",
                async Task<Results<Created<OrderResponse>, UnauthorizedHttpResult>>(
                    CreateOrderRequest request,
                    ClaimsPrincipal principal,
                    IOrderService service,
                    CancellationToken cancellationToken) =>
                {
                    if (!TryGetUserId(principal, out var userId))
                    {
                        return TypedResults.Unauthorized();
                    }

                    var order = await service.CreateAsync(userId, request, cancellationToken,
                        principal.FindFirst("email")?.Value, principal.FindFirst("phone_number")?.Value);
                    return TypedResults.Created($"/api/orders/{order.Id}", order);
                })
            .RequireAuthorization()
            .WithName("CreateOrder")
            .WithSummary("Place an order")
            .WithDescription("Prices and snapshots each item using the current Catalog data.")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

        orders.MapGet(
                "/{orderId:guid}",
                async Task<Results<Ok<OrderResponse>, NotFound, UnauthorizedHttpResult>>(
                    Guid orderId,
                    ClaimsPrincipal principal,
                    IOrderService service,
                    CancellationToken cancellationToken) =>
                {
                    if (!TryGetUserId(principal, out var userId))
                    {
                        return TypedResults.Unauthorized();
                    }

                    var order = await service.GetAsync(orderId, userId, cancellationToken);
                    return order is null ? TypedResults.NotFound() : TypedResults.Ok(order);
                })
            .RequireAuthorization()
            .WithName("GetOrder")
            .WithSummary("Get order details and current status")
            .WithDescription("Returns an order only when it belongs to the authenticated user.")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return endpoints;
    }

    private static bool TryGetUserId(ClaimsPrincipal principal, out Guid userId) =>
        Guid.TryParse(principal.FindFirst("sub")?.Value, out userId);
}
