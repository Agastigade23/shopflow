using Notification.Application.Abstractions;
using Notification.Application.Services;
using Notification.Domain;
using ShopFlow.Contracts;

namespace Notification.Tests;

public sealed class NotificationServiceTests
{
    [Fact]
    public async Task Order_created_produces_an_order_placed_notification()
    {
        var sender = new RecordingSender();
        var service = new NotificationService(sender, new SetProcessedEventStore());
        var order = new OrderCreated
        {
            OrderId = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            Total = 148m,
            Currency = "USD",
            Items = [new OrderItem { ProductId = "studio-headphones", Name = "Studio Headphones", Quantity = 1, UnitPrice = 148m }],
        };

        await service.NotifyAsync(order, CancellationToken.None);

        var message = Assert.Single(sender.Sent);
        Assert.Equal(NotificationKind.OrderPlaced, message.Kind);
        Assert.Equal(order.OrderId, message.OrderId);
        Assert.Equal(order.UserId, message.UserId);
        Assert.Equal(order.EventId, message.SourceEventId);
        Assert.Contains("148.00 USD", message.Body);
    }

    [Fact]
    public async Task Payment_completed_produces_a_payment_notification()
    {
        var sender = new RecordingSender();
        var service = new NotificationService(sender, new SetProcessedEventStore());
        var payment = new PaymentCompleted { OrderId = Guid.NewGuid(), PaymentId = Guid.NewGuid(), Amount = 38m, Currency = "USD" };

        await service.NotifyAsync(payment, CancellationToken.None);

        var message = Assert.Single(sender.Sent);
        Assert.Equal(NotificationKind.PaymentCompleted, message.Kind);
        Assert.Contains("38.00 USD", message.Body);
    }

    [Theory]
    [InlineData(false, "different payment method")]
    [InlineData(true, "try again automatically")]
    public async Task Payment_failed_notification_depends_on_whether_it_is_retryable(bool retryable, string expected)
    {
        var sender = new RecordingSender();
        var service = new NotificationService(sender, new SetProcessedEventStore());
        var failure = new PaymentFailed { OrderId = Guid.NewGuid(), Reason = "Card declined.", Retryable = retryable };

        await service.NotifyAsync(failure, CancellationToken.None);

        var message = Assert.Single(sender.Sent);
        Assert.Equal(NotificationKind.PaymentFailed, message.Kind);
        Assert.Contains("Card declined.", message.Body);
        Assert.Contains(expected, message.Body);
    }

    [Fact]
    public async Task Order_status_change_produces_a_status_notification()
    {
        var sender = new RecordingSender();
        var service = new NotificationService(sender, new SetProcessedEventStore());
        var change = new OrderStatusChanged { OrderId = Guid.NewGuid(), PreviousStatus = "Pending", CurrentStatus = "Completed" };

        await service.NotifyAsync(change, CancellationToken.None);

        var message = Assert.Single(sender.Sent);
        Assert.Equal(NotificationKind.OrderStatusChanged, message.Kind);
        Assert.Contains("Completed", message.Subject);
        Assert.Contains("Pending", message.Body);
    }

    [Fact]
    public async Task Redelivered_event_is_sent_only_once()
    {
        var sender = new RecordingSender();
        var service = new NotificationService(sender, new SetProcessedEventStore());
        var change = new OrderStatusChanged { OrderId = Guid.NewGuid(), PreviousStatus = "Pending", CurrentStatus = "Completed" };

        await service.NotifyAsync(change, CancellationToken.None);
        await service.NotifyAsync(change, CancellationToken.None);

        Assert.Single(sender.Sent);
    }

    [Fact]
    public async Task Failed_send_is_not_marked_processed_so_a_retry_still_delivers()
    {
        var sender = new RecordingSender { FailNext = true };
        var service = new NotificationService(sender, new SetProcessedEventStore());
        var change = new OrderStatusChanged { OrderId = Guid.NewGuid(), PreviousStatus = "Pending", CurrentStatus = "Failed" };

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.NotifyAsync(change, CancellationToken.None));
        await service.NotifyAsync(change, CancellationToken.None);

        Assert.Single(sender.Sent);
    }

    private sealed class RecordingSender : INotificationSender
    {
        public List<NotificationMessage> Sent { get; } = [];
        public bool FailNext { get; set; }

        public Task SendAsync(NotificationMessage message, CancellationToken cancellationToken)
        {
            if (FailNext)
            {
                FailNext = false;
                throw new InvalidOperationException("Simulated delivery failure.");
            }

            Sent.Add(message);
            return Task.CompletedTask;
        }
    }

    private sealed class SetProcessedEventStore : IProcessedEventStore
    {
        private readonly HashSet<Guid> _processed = [];

        public Task<bool> IsProcessedAsync(Guid eventId, CancellationToken cancellationToken) =>
            Task.FromResult(_processed.Contains(eventId));

        public Task MarkProcessedAsync(Guid eventId, CancellationToken cancellationToken)
        {
            _processed.Add(eventId);
            return Task.CompletedTask;
        }
    }
}
