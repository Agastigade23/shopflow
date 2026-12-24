using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Payment.Domain;
using Payment.Infrastructure.Persistence;
using ShopFlow.Contracts;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Payment.Tests;

[Collection(PaymentIntegrationCollection.Name)]
public sealed class OrderCreatedConsumerIntegrationTests(PaymentApiFixture fixture)
{
    [Fact]
    public async Task Order_created_event_produces_a_completed_payment()
    {
        var order = NewOrder(148m);

        await PublishAsync(order);
        var payment = await WaitForPaymentAsync(order.OrderId);

        Assert.Equal(PaymentStatus.Completed, payment.Status);
        Assert.Equal(148m, payment.Amount);
        Assert.Equal(order.UserId, payment.UserId);
    }

    [Fact]
    public async Task Declined_charge_produces_a_failed_payment()
    {
        var order = NewOrder(DeterministicPaymentGateway.DeclinedAmount);

        await PublishAsync(order);
        var payment = await WaitForPaymentAsync(order.OrderId);

        Assert.Equal(PaymentStatus.Failed, payment.Status);
        Assert.Contains("declined", payment.FailureReason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Duplicate_order_created_events_create_only_one_payment()
    {
        var order = NewOrder(99m);

        await PublishAsync(order);
        await PublishAsync(order);
        await WaitForPaymentAsync(order.OrderId);
        await Task.Delay(TimeSpan.FromSeconds(3));

        using var scope = fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PaymentDbContext>();
        var count = await db.Payments.CountAsync(payment => payment.OrderId == order.OrderId);
        Assert.Equal(1, count);
    }

    [Fact]
    public async Task Poison_message_is_moved_to_the_RabbitMQ_error_queue_after_retries()
    {
        await PublishAsync(NewOrder(99m) with { Currency = new string('X', 300) });

        using var client = new HttpClient { BaseAddress = fixture.RabbitManagementAddress };
        var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes("payment_tests:payment_tests"));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", credentials);
        var deadline = DateTime.UtcNow.AddSeconds(90);
        var observedQueues = Array.Empty<string>();

        while (DateTime.UtcNow < deadline)
        {
            using var response = await client.GetAsync("/api/queues");
            response.EnsureSuccessStatusCode();
            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            observedQueues = document.RootElement.EnumerateArray()
                .Select(queue =>
                {
                    var vhost = queue.TryGetProperty("vhost", out var vhostElement)
                        ? vhostElement.GetString()
                        : null;
                    var name = queue.TryGetProperty("name", out var nameElement)
                        ? nameElement.GetString()
                        : null;
                    var messages = queue.TryGetProperty("messages", out var messagesElement)
                        ? messagesElement.GetInt32()
                        : 0;
                    return $"{vhost ?? "<unknown>"}/{name ?? "<unknown>"} ({messages})";
                })
                .ToArray();
            var errorQueueHasMessage = document.RootElement.EnumerateArray().Any(queue =>
            {
                var vhost = queue.TryGetProperty("vhost", out var vhostElement)
                    ? vhostElement.GetString()
                    : null;
                var name = queue.TryGetProperty("name", out var nameElement)
                    ? nameElement.GetString()
                    : null;
                var messages = queue.TryGetProperty("messages", out var messagesElement)
                    ? messagesElement.GetInt32()
                    : 0;
                return vhost == "/" &&
                    name is not null &&
                    name.EndsWith("_error", StringComparison.OrdinalIgnoreCase) &&
                    messages > 0;
            });
            if (errorQueueHasMessage)
            {
                return;
            }

            await Task.Delay(500);
        }

        Assert.Fail($"RabbitMQ did not route the poison event to an error queue. Queues: {string.Join(", ", observedQueues)}");
    }

    private static OrderCreated NewOrder(decimal total) => new()
    {
        OrderId = Guid.NewGuid(),
        UserId = Guid.NewGuid(),
        Total = total,
        Currency = "USD",
        Items = [new OrderItem { ProductId = "studio-headphones", Name = "Studio Headphones", Quantity = 1, UnitPrice = total }],
    };

    // IBus publishes straight to the broker; the scoped IPublishEndpoint would go through the outbox.
    private Task PublishAsync(OrderCreated order) =>
        fixture.Factory.Services.GetRequiredService<IBus>().Publish(order);

    private async Task<PaymentTransaction> WaitForPaymentAsync(Guid orderId)
    {
        var deadline = DateTime.UtcNow.AddSeconds(30);
        while (DateTime.UtcNow < deadline)
        {
            using var scope = fixture.Factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<PaymentDbContext>();
            var payment = await db.Payments.AsNoTracking()
                .FirstOrDefaultAsync(candidate => candidate.OrderId == orderId);
            if (payment is not null)
            {
                return payment;
            }

            await Task.Delay(250);
        }

        throw new TimeoutException($"No payment was recorded for order {orderId} within 30 seconds.");
    }
}
