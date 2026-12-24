using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using Order.Application.Contracts;
using Order.Domain;
using ShopFlow.Contracts;

namespace Order.Tests;

[Collection(OrderIntegrationCollection.Name)]
public sealed class OrderApiIntegrationTests(OrderApiFixture fixture)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    [Fact]
    public async Task CreateOrder_usesCatalogSnapshot_and_scopes_reads_to_owner()
    {
        using var owner = CreateClient("order-user-1");
        using var response = await owner.PostAsJsonAsync("/orders", CreateRequest("studio-headphones", 2));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var order = await response.Content.ReadFromJsonAsync<OrderResponse>(JsonOptions);
        Assert.NotNull(order);
        Assert.Equal($"/api/orders/{order.Id}", response.Headers.Location?.OriginalString);
        Assert.Equal(Guid.Parse("10000000-0000-0000-0000-000000000001"), order.UserId);
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Equal(296m, order.Total);
        Assert.Equal("Studio Headphones", Assert.Single(order.Items).Name);
        Assert.Null(order.Items[0].ImageUrl);

        using var ownerRead = await owner.GetAsync($"/orders/{order.Id}");
        Assert.Equal(HttpStatusCode.OK, ownerRead.StatusCode);
        using var otherUser = CreateClient("order-user-2");
        using var otherRead = await otherUser.GetAsync($"/orders/{order.Id}");
        Assert.Equal(HttpStatusCode.NotFound, otherRead.StatusCode);
        var otherOrders = await otherUser.GetFromJsonAsync<OrderResponse[]>("/orders", JsonOptions);
        Assert.Empty(otherOrders!);
    }

    [Fact]
    public async Task CreateOrder_rejects_missing_products_and_insufficient_stock()
    {
        using var client = CreateClient("order-user-1");
        using var missing = await client.PostAsJsonAsync("/orders", CreateRequest("unknown-product", 1));
        using var insufficient = await client.PostAsJsonAsync("/orders", CreateRequest("trail-bottle", 2));
        using var invalidQuantity = await client.PostAsJsonAsync("/orders", CreateRequest("studio-headphones", 0));

        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, insufficient.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalidQuantity.StatusCode);
    }

    [Fact]
    public async Task Payment_result_updates_order_idempotently()
    {
        using var client = CreateClient("order-user-1");
        using var response = await client.PostAsJsonAsync("/orders", CreateRequest("studio-headphones", 1));
        var order = await response.Content.ReadFromJsonAsync<OrderResponse>(JsonOptions);
        Assert.NotNull(order);

        using var scope = fixture.Factory.Services.CreateAsyncScope();
        var bus = scope.ServiceProvider.GetRequiredService<IBus>();
        var payment = new PaymentCompleted
        {
            OrderId = order.Id,
            PaymentId = Guid.NewGuid(),
            Amount = order.Total,
            Currency = order.Currency,
        };
        await bus.Publish(payment);
        await WaitForStatusAsync(client, order.Id, OrderStatus.Completed);

        await bus.Publish(new PaymentFailed
        {
            OrderId = order.Id,
            Reason = "Duplicate payment result",
            Retryable = false,
        });
        var unchanged = await ReadUntilSettledAsync(client, order.Id);
        Assert.Equal(OrderStatus.Completed, unchanged.Status);
    }

    [Fact]
    public async Task CreateOrder_publishes_outbox_event_with_catalog_snapshot()
    {
        using var scope = fixture.Factory.Services.CreateScope();
        var connector = scope.ServiceProvider.GetRequiredService<IReceiveEndpointConnector>();
        var createdEvent = new TaskCompletionSource<OrderCreated>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var statusEvent = new TaskCompletionSource<OrderStatusChanged>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var endpoint = connector.ConnectReceiveEndpoint(
            $"order-created-test-{Guid.NewGuid():N}",
            (_, receiveEndpoint) =>
            {
                receiveEndpoint.Handler<OrderCreated>(context =>
                {
                    createdEvent.TrySetResult(context.Message);
                    return Task.CompletedTask;
                });
                receiveEndpoint.Handler<OrderStatusChanged>(context =>
                {
                    statusEvent.TrySetResult(context.Message);
                    return Task.CompletedTask;
                });
            });

        try
        {
            await endpoint.Ready;
            using var client = CreateClient("order-user-1");
            using var response = await client.PostAsJsonAsync("/orders", CreateRequest("studio-headphones", 1));
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            var order = await response.Content.ReadFromJsonAsync<OrderResponse>(JsonOptions);
            Assert.NotNull(order);
            var message = await createdEvent.Task.WaitAsync(TimeSpan.FromSeconds(10));
            Assert.Equal("studio-headphones", Assert.Single(message.Items).ProductId);
            Assert.Equal(148m, message.Total);
            Assert.Equal(Guid.Parse("10000000-0000-0000-0000-000000000001"), message.UserId);

            var bus = scope.ServiceProvider.GetRequiredService<IBus>();
            await bus.Publish(new PaymentCompleted
            {
                OrderId = order.Id,
                PaymentId = Guid.NewGuid(),
                Amount = order.Total,
                Currency = order.Currency,
            });
            var status = await statusEvent.Task.WaitAsync(TimeSpan.FromSeconds(10));
            Assert.Equal(order.Id, status.OrderId);
            Assert.Equal("Pending", status.PreviousStatus);
            Assert.Equal("Completed", status.CurrentStatus);
        }
        finally
        {
            await endpoint.StopAsync();
        }
    }

    [Fact]
    public async Task CreateOrder_outbox_publishes_after_broker_recovers()
    {
        using var scope = fixture.Factory.Services.CreateScope();
        var connector = scope.ServiceProvider.GetRequiredService<IReceiveEndpointConnector>();
        var createdEvent = new TaskCompletionSource<OrderCreated>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var endpoint = connector.ConnectReceiveEndpoint(
            $"order-outbox-recovery-{Guid.NewGuid():N}",
            (_, receiveEndpoint) =>
                receiveEndpoint.Handler<OrderCreated>(context =>
                {
                    createdEvent.TrySetResult(context.Message);
                    return Task.CompletedTask;
                }));

        try
        {
            await endpoint.Ready;
            using var client = CreateClient("order-user-1");
            await fixture.StopRabbitMqAsync();
            using var response = await client.PostAsJsonAsync("/orders", CreateRequest("studio-headphones", 1));
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            await fixture.StartRabbitMqAsync();
            var message = await createdEvent.Task.WaitAsync(TimeSpan.FromSeconds(180));
            Assert.Equal("studio-headphones", Assert.Single(message.Items).ProductId);
        }
        finally
        {
            await fixture.StartRabbitMqAsync();
            await endpoint.StopAsync();
        }
    }

    private HttpClient CreateClient(string token)
    {
        var client = fixture.Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static CreateOrderRequest CreateRequest(string productId, int quantity) =>
        new()
        {
            Items = [new CreateOrderItemRequest { ProductId = productId, Quantity = quantity }],
            ShippingAddress = new ShippingAddressRequest
            {
                Name = "Alex Morgan",
                AddressLine1 = "100 Main Street",
                AddressLine2 = "Apt 4",
                City = "Seattle",
                Region = "WA",
                PostalCode = "98101",
                Country = "US",
            },
        };

    private static async Task WaitForStatusAsync(
        HttpClient client,
        Guid orderId,
        OrderStatus expectedStatus)
    {
        for (var attempt = 0; attempt < 50; attempt++)
        {
            var order = await ReadUntilSettledAsync(client, orderId);
            if (order.Status == expectedStatus)
            {
                return;
            }

            await Task.Delay(100);
        }

        Assert.Fail($"Order {orderId} did not reach {expectedStatus}.");
    }

    private static async Task<OrderResponse> ReadUntilSettledAsync(HttpClient client, Guid orderId)
    {
        using var response = await client.GetAsync($"/orders/{orderId}");
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<OrderResponse>(JsonOptions))!;
    }
}
