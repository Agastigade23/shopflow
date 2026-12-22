using Notification.Domain;

namespace Notification.Application.Abstractions;

/// <summary>Delivery channel (email, SMS, push...). The local implementation writes to the log.</summary>
public interface INotificationSender
{
    Task SendAsync(NotificationMessage message, CancellationToken cancellationToken);
}
