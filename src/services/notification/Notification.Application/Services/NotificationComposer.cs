using Notification.Domain;
using ShopFlow.Contracts;

namespace Notification.Application.Services;

internal static class NotificationComposer
{
    public static NotificationMessage Compose(OrderCreated message)
    {
        var itemCount = message.Items.Sum(item => item.Quantity);
        var itemLabel = itemCount == 1 ? "item" : "items";
        return new NotificationMessage(
            message.EventId,
            NotificationKind.OrderPlaced,
            message.OrderId,
            message.UserId,
            $"Order {ShortId(message.OrderId)} received",
            FormattableString.Invariant(
                $"Thanks for your order. We received {itemCount} {itemLabel} totalling {message.Total:0.00} {message.Currency}."),
            message.OccurredAt);
    }

    public static NotificationMessage Compose(PaymentCompleted message) =>
        new(
            message.EventId,
            NotificationKind.PaymentCompleted,
            message.OrderId,
            null,
            $"Payment received for order {ShortId(message.OrderId)}",
            FormattableString.Invariant(
                $"We received your payment of {message.Amount:0.00} {message.Currency}."),
            message.OccurredAt);

    public static NotificationMessage Compose(PaymentFailed message) =>
        new(
            message.EventId,
            NotificationKind.PaymentFailed,
            message.OrderId,
            null,
            $"Payment failed for order {ShortId(message.OrderId)}",
            message.Retryable
                ? $"{message.Reason} We will try again automatically."
                : $"{message.Reason} Please place the order again or use a different payment method.",
            message.OccurredAt);

    public static NotificationMessage Compose(OrderStatusChanged message) =>
        new(
            message.EventId,
            NotificationKind.OrderStatusChanged,
            message.OrderId,
            null,
            $"Order {ShortId(message.OrderId)} is now {message.CurrentStatus}",
            $"The status of your order changed from {message.PreviousStatus} to {message.CurrentStatus}.",
            message.OccurredAt);

    private static string ShortId(Guid orderId) => orderId.ToString("N")[..8];
}
