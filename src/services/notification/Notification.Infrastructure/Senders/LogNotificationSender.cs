using Microsoft.Extensions.Logging;
using Notification.Application.Abstractions;
using Notification.Domain;

namespace Notification.Infrastructure.Senders;

/// <summary>Stand-in for an email/SMS provider: writes the notification to the structured log.</summary>
public sealed class LogNotificationSender(ILogger<LogNotificationSender> logger) : INotificationSender
{
    public Task SendAsync(NotificationMessage message, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Notification {Kind} for order {OrderId} (user {UserId}): {Subject} - {Body}",
            message.Kind,
            message.OrderId,
            message.UserId,
            message.Subject,
            message.Body);
        return Task.CompletedTask;
    }
}
